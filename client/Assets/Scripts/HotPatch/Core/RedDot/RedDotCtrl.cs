using System;
using System.Buffers;
using System.Collections.Generic;
using Game.Core.Internal;
using Game.Logger;

namespace Game.Core
{
    public sealed class RedDotCtrl : GameController<RedDotCtrl>
    {
        private const int ChildrenBufferCapacity = 8;
        private const int SubtreeCapacity = 16;

        private RedDotTrie _trie;
        private RedDotDataStore _data;
        private List<int> _childrenBuffer = new(ChildrenBufferCapacity);
        private List<int> _subtreeIndices = new(SubtreeCapacity);
        private List<int> _dirtyIndices = new();
        private HashSet<int> _dirtyIndexSet = new();

        public RedDotTrie Trie => _trie;
        public RedDotDataStore Data => _data;

        protected override void OnInit()
        {
            _trie = new RedDotTrie();
            _data = new RedDotDataStore();
            RedDotPathsRegistration.RegisterAll(this);
        }

        protected override void OnDispose()
        {
            _trie?.Clear();
            _trie = null;
            _data?.Clear();
            _data = null;
            _subtreeIndices?.Clear();
            _subtreeIndices = null;
            _childrenBuffer?.Clear();
            _childrenBuffer = null;
            _dirtyIndices?.Clear();
            _dirtyIndices = null;
            _dirtyIndexSet?.Clear();
            _dirtyIndexSet = null;
        }

        #region 对外接口

        public void RegisterNode(string path, string parentPath)
        {
            int nodeIndex = _trie.RegisterStatic(path, parentPath);
            _data.EnsureCapacity(nodeIndex);
        }

        public void SetRedDot(string path, int count, RedDotType type = RedDotType.Normal, params RedDotSegment[] childIds)
        {
            if (string.IsNullOrEmpty(path))
                return;

            if (count > 0 && type == RedDotType.None)
            {
                GameLogger.LogWarning($"[RedDotCtrl] SetRedDot: path={path}, count={count} with RedDotType.None ignored", Channel.UI);
                return;
            }

            int childCount = childIds?.Length ?? 0;
            int nodeIndex;
            if (childCount == 0 || count <= 0)
            {
                if (!TryGetNodeIndex(path, childIds, out nodeIndex))
                {
                    if (childCount == 0)
                        GameLogger.LogWarning($"[RedDotCtrl] SetRedDot: path={path} not registered", Channel.UI);

                    return;
                }
            }
            else if (!TryEnsureDynamic(path, childIds, out nodeIndex))
                return;

            SetRedDotByIndex(nodeIndex, count, type);
            if (count <= 0)
                RemoveEmptyDynamicBranch(nodeIndex);
        }

        public RedDotState GetState(string path, params RedDotSegment[] childIds)
        {
            if (!TryGetNodeIndex(path, childIds, out int nodeIndex))
                return RedDotState.Empty;

            return GetNodeState(nodeIndex);
        }

        public bool AddListener(string path, Action<RedDotState> callback, params RedDotSegment[] childIds)
        {
            if (callback == null)
                return false;

            if (childIds == null || childIds.Length == 0)
            {
                if (string.IsNullOrEmpty(path))
                {
                    callback.Invoke(RedDotState.Empty);
                    return false;
                }

                if (!TryGetNodeIndex(path, childIds, out int staticIndex))
                {
                    GameLogger.LogWarning($"[RedDotCtrl] AddListener: path={path} not registered", Channel.UI);
                    return false;
                }

                AddListenerAtIndex(staticIndex, callback);
                return true;
            }

            if (!TryEnsureDynamic(path, childIds, out int nodeIndex))
                return false;

            AddListenerAtIndex(nodeIndex, callback);
            return true;
        }

        public void RemoveListener(string path, Action<RedDotState> callback, params RedDotSegment[] childIds)
        {
            if (callback == null || !TryGetNodeIndex(path, childIds, out int nodeIndex))
                return;

            _data.RemoveListener(nodeIndex, callback);
            RemoveEmptyDynamicBranch(nodeIndex);
        }

        public void ClearNode(string path, params RedDotSegment[] childIds)
        {
            if (!TryGetNodeIndex(path, childIds, out int nodeIndex))
                return;

            ClearSubtree(nodeIndex);
        }

        public void FlushNotifications()
        {
            if (!IsInitialized || _dirtyIndices == null || _dirtyIndices.Count == 0)
                return;

            int count = _dirtyIndices.Count;
            int[] snapshot = ArrayPool<int>.Shared.Rent(count);
            _dirtyIndices.CopyTo(snapshot, 0);
            _dirtyIndices.Clear();
            int nextIndex = 0;
            try
            {
                while (nextIndex < count && _trie != null)
                {
                    int nodeIndex = snapshot[nextIndex++];
                    // 尚未派发的节点继续去重，保证回调对这些节点的写入合并到本批。
                    _dirtyIndexSet.Remove(nodeIndex);
                    if (nodeIndex == 0 || _trie.IsActiveNode(nodeIndex))
                        _data.NotifyListeners(nodeIndex, GetNodeState(nodeIndex));
                }
            }
            finally
            {
                if (_dirtyIndexSet != null)
                {
                    for (int i = nextIndex; i < count; i++)
                        _dirtyIndexSet.Remove(snapshot[i]);
                }

                ArrayPool<int>.Shared.Return(snapshot);
            }
        }

        #endregion

        #region 节点更新

        private void SetRedDotByIndex(int nodeIndex, int count, RedDotType type)
        {
            if (count < 0)
            {
                GameLogger.LogWarning($"[RedDotCtrl] SetRedDot: count={count} < 0, clamped to 0", Channel.UI);
                count = 0;
            }

            RedDotType oldFlags = _data.GetTypeFlags(nodeIndex);
            int delta = _data.SetSelf(nodeIndex, count, type, out int numberDelta);
            RedDotType newFlags = _data.RefreshTypeFlags(nodeIndex);
            if (delta == 0 && numberDelta == 0 && oldFlags == newFlags)
                return;

            MarkDirty(nodeIndex);
            UpdateParents(_trie.GetParentIndex(nodeIndex), delta, numberDelta, oldFlags, newFlags);
        }

        private void UpdateParents(int parentIndex, int delta, int numberDelta, RedDotType oldChildFlags,
            RedDotType newChildFlags)
        {
            int current = parentIndex;
            while (current != RedDotTrie.InvalidIndex)
            {
                RedDotType oldFlags = _data.GetTypeFlags(current);
                _data.AddDeltaToTotal(current, delta, numberDelta);
                _data.ApplyChildFlagsChange(current, oldChildFlags, newChildFlags);
                RedDotType newFlags = _data.RefreshTypeFlags(current);
                if (delta == 0 && numberDelta == 0 && oldFlags == newFlags)
                    return;

                MarkDirty(current);
                oldChildFlags = oldFlags;
                newChildFlags = newFlags;
                current = _trie.GetParentIndex(current);
            }
        }

        private void MarkDirty(int nodeIndex)
        {
            if (!_data.HasListeners(nodeIndex))
                return;

            // 有监听的节点不会被回收，派发前下标仍然指向同一个节点。
            if (_dirtyIndexSet.Add(nodeIndex))
                _dirtyIndices.Add(nodeIndex);
        }

        private void AddListenerAtIndex(int nodeIndex, Action<RedDotState> callback)
        {
            _data.AddListener(nodeIndex, callback);
            callback.Invoke(GetNodeState(nodeIndex));
        }

        private RedDotState GetNodeState(int nodeIndex)
        {
            return _data.GetState(nodeIndex, _trie.GetStaticPath(nodeIndex));
        }

        private void ClearSubtree(int rootIndex)
        {
            int start = _subtreeIndices.Count;
            _subtreeIndices.Add(rootIndex);
            for (int i = start; i < _subtreeIndices.Count; i++)
            {
                _trie.GetChildren(_subtreeIndices[i], _childrenBuffer);
                foreach (int childIndex in _childrenBuffer)
                    _subtreeIndices.Add(childIndex);
            }

            int end = _subtreeIndices.Count;
            for (int i = end - 1; i >= start; i--)
            {
                int index = _subtreeIndices[i];
                SetRedDotByIndex(index, 0, RedDotType.Normal);
                TryRemoveEmptyDynamicLeaf(index);
            }

            _subtreeIndices.RemoveRange(start, _subtreeIndices.Count - start);
        }

        #endregion

        #region 路径查找

        private bool TryGetNodeIndex(string path, RedDotSegment[] childIds, out int nodeIndex)
        {
            if (!_trie.TryGetStatic(path, out nodeIndex))
                return false;

            if (childIds == null)
                return true;

            for (int i = 0; i < childIds.Length; i++)
            {
                if (!_trie.TryGetChild(nodeIndex, childIds[i], out nodeIndex))
                    return false;
            }

            return true;
        }

        private bool TryEnsureDynamic(string path, RedDotSegment[] childIds, out int nodeIndex)
        {
            if (!_trie.TryGetStatic(path, out int parentIndex))
            {
                GameLogger.LogWarning($"[RedDotCtrl] Dynamic path root {path} not registered", Channel.UI);
                nodeIndex = RedDotTrie.InvalidIndex;
                return false;
            }

            for (int i = 0; i < childIds.Length - 1; i++)
                parentIndex = AddDynamic(parentIndex, childIds[i]);

            nodeIndex = AddDynamic(parentIndex, childIds[childIds.Length - 1]);
            return true;
        }

        private int AddDynamic(int parentIndex, RedDotSegment segment)
        {
            int nodeIndex = _trie.GetOrAddDynamic(parentIndex, segment);
            _data.EnsureCapacity(nodeIndex);
            return nodeIndex;
        }

        #endregion

        #region 动态节点

        private bool TryRemoveEmptyDynamicLeaf(int nodeIndex)
        {
            if (_data.GetTotalCount(nodeIndex) != 0 || _data.HasListeners(nodeIndex))
                return false;

            if (!_trie.TryRemoveDynamic(nodeIndex))
                return false;

            _data.ResetNode(nodeIndex);
            return true;
        }

        private void RemoveEmptyDynamicBranch(int nodeIndex)
        {
            int current = nodeIndex;
            while (current != RedDotTrie.InvalidIndex)
            {
                int parentIndex = _trie.GetParentIndex(current);
                if (!TryRemoveEmptyDynamicLeaf(current))
                    return;

                current = parentIndex;
            }
        }

        #endregion
    }
}
