using System;
using System.Buffers;
using System.Collections.Generic;
using Game.Core.Internal;
using Game.Logger;

namespace Game.Core
{
    public sealed class RedDotCtrl : GameController<RedDotCtrl>
    {
        private const long EmptyPathHash = 0L;
        private const int ChildrenBufferCapacity = 8;
        private const int SubtreeCapacity = 16;

        private RedDotTrie _trie;
        private RedDotDataStore _data;
        private List<int> _childrenBuffer = new(ChildrenBufferCapacity);
        private List<int> _subtreeIndices = new(SubtreeCapacity);
        private HashSet<long> _staticPathHashes = new();
        private List<long> _dirtyPaths = new();
        private HashSet<long> _dirtyPathSet = new();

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
            _staticPathHashes?.Clear();
            _staticPathHashes = null;
            _subtreeIndices?.Clear();
            _subtreeIndices = null;
            _childrenBuffer?.Clear();
            _childrenBuffer = null;
            _dirtyPaths?.Clear();
            _dirtyPaths = null;
            _dirtyPathSet?.Clear();
            _dirtyPathSet = null;
        }

        #region 对外接口

        public int RegisterNode(long pathHash, long parentPathHash, bool isStatic = false)
        {
            int nodeIndex = _trie.RegisterNode(pathHash, parentPathHash);
            _data.EnsureCapacity(nodeIndex);

            if (isStatic)
                _staticPathHashes.Add(pathHash);

            return nodeIndex;
        }

        public void SetRedDot(long pathHash, int count, RedDotType type = RedDotType.Normal, params long[] childIds)
        {
            if (pathHash == EmptyPathHash)
                return;

            if (count > 0 && type == RedDotType.None)
            {
                GameLogger.LogWarning($"[RedDotCtrl] SetRedDot: pathHash=0x{pathHash:X16}, count={count} "
                    + "with RedDotType.None ignored", Channel.UI);
                return;
            }

            int nodeIndex;
            if (childIds == null || childIds.Length == 0)
            {
                if (!TryGetNodeIndex(pathHash, null, out nodeIndex))
                {
                    GameLogger.LogWarning($"[RedDotCtrl] SetRedDot: pathHash=0x{pathHash:X16} not registered", Channel.UI);
                    return;
                }
            }
            else if (count <= 0)
            {
                if (!TryGetNodeIndex(pathHash, childIds, out nodeIndex))
                    return;
            }
            else
            {
                if (!TryRegisterDynamicParents(pathHash, childIds, out long parentHash))
                    return;

                nodeIndex = RegisterDynamicNode(parentHash, childIds[^1]);
            }

            SetRedDotByIndex(nodeIndex, count, type);
            if (count <= 0)
                RemoveEmptyDynamicBranch(nodeIndex);
        }

        public RedDotState GetState(long pathHash, params long[] childIds)
        {
            long leafHash = ResolvePathHash(pathHash, childIds);
            if (leafHash == EmptyPathHash)
                return RedDotState.Empty;

            return _data.GetState(_trie.FindIndex(leafHash), leafHash);
        }

        public int GetRedDot(long pathHash, params long[] childIds)
        {
            return TryGetNodeIndex(pathHash, childIds, out int nodeIndex) ? _data.GetTotalCount(nodeIndex) : 0;
        }

        public int GetSelfRedDot(long pathHash, params long[] childIds)
        {
            return TryGetNodeIndex(pathHash, childIds, out int nodeIndex) ? _data.GetSelfCount(nodeIndex) : 0;
        }

        public bool AddListener(long pathHash, Action<RedDotState> callback, params long[] childIds)
        {
            if (callback == null)
                return false;

            if (childIds == null || childIds.Length == 0)
            {
                if (pathHash == EmptyPathHash)
                {
                    callback.Invoke(RedDotState.Empty);
                    return false;
                }

                if (!TryGetNodeIndex(pathHash, null, out int staticIndex))
                {
                    GameLogger.LogWarning($"[RedDotCtrl] AddListener: pathHash=0x{pathHash:X16} not registered", Channel.UI);
                    return false;
                }

                AddListenerAtIndex(staticIndex, pathHash, callback);
                return true;
            }

            if (!TryRegisterDynamicParents(pathHash, childIds, out long parentHash))
                return false;

            int nodeIndex = RegisterDynamicNode(parentHash, childIds[^1]);
            AddListenerAtIndex(nodeIndex, _trie.GetPathHash(nodeIndex), callback);
            return true;
        }

        public void RemoveListener(long pathHash, Action<RedDotState> callback, params long[] childIds)
        {
            if (callback == null || !TryGetNodeIndex(pathHash, childIds, out int nodeIndex))
                return;

            _data.RemoveListener(nodeIndex, callback);
            RemoveEmptyDynamicBranch(nodeIndex);
        }

        public void ClearNode(long pathHash, params long[] childIds)
        {
            if (!TryGetNodeIndex(pathHash, childIds, out int nodeIndex))
                return;

            ClearSubtree(nodeIndex);
        }

        public void FlushNotifications()
        {
            if (!IsInitialized || _dirtyPaths == null || _dirtyPaths.Count == 0)
                return;

            int count = _dirtyPaths.Count;
            long[] snapshot = ArrayPool<long>.Shared.Rent(count);
            _dirtyPaths.CopyTo(snapshot, 0);
            _dirtyPaths.Clear();
            int nextIndex = 0;
            try
            {
                while (nextIndex < count && _trie != null)
                {
                    long pathHash = snapshot[nextIndex++];
                    // 尚未派发的路径继续去重，保证回调对这些路径的写入合并到本批。
                    _dirtyPathSet.Remove(pathHash);
                    int nodeIndex = _trie.FindIndex(pathHash);
                    if (nodeIndex != RedDotTrie.InvalidIndex)
                        _data.NotifyListeners(nodeIndex, _data.GetState(nodeIndex, pathHash));
                }
            }
            finally
            {
                if (_dirtyPathSet != null)
                {
                    for (int i = nextIndex; i < count; i++)
                        _dirtyPathSet.Remove(snapshot[i]);
                }

                ArrayPool<long>.Shared.Return(snapshot);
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

        private void UpdateParents(int parentIndex, int delta, int numberDelta, RedDotType oldChildFlags, RedDotType newChildFlags)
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

            long pathHash = _trie.GetPathHash(nodeIndex);
            if (_dirtyPathSet.Add(pathHash))
                _dirtyPaths.Add(pathHash);
        }

        private void AddListenerAtIndex(int nodeIndex, long pathHash, Action<RedDotState> callback)
        {
            _data.AddListener(nodeIndex, callback);
            callback.Invoke(_data.GetState(nodeIndex, pathHash));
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

        private bool TryGetNodeIndex(long pathHash, long[] childIds, out int nodeIndex)
        {
            long leafHash = ResolvePathHash(pathHash, childIds);
            nodeIndex = leafHash == EmptyPathHash ? RedDotTrie.InvalidIndex : _trie.FindIndex(leafHash);
            return nodeIndex != RedDotTrie.InvalidIndex;
        }

        private long ResolvePathHash(long pathHash, long[] childIds)
        {
            if (childIds == null)
                return pathHash;

            long leafHash = pathHash;
            for (int i = 0; i < childIds.Length; i++)
                leafHash = RedDotHash.ComputeDynamic(leafHash, childIds[i]);

            return leafHash;
        }

        #endregion

        #region 动态节点

        private int RegisterDynamicNode(long parentHash, long childId)
        {
            long pathHash = RedDotHash.ComputeDynamic(parentHash, childId);
            return RegisterNode(pathHash, parentHash);
        }

        private bool TryRegisterDynamicParents(long staticHash, long[] childIds, out long parentHash)
        {
            parentHash = staticHash;
            if (!TryGetNodeIndex(staticHash, null, out _))
            {
                GameLogger.LogWarning($"[RedDotCtrl] Dynamic path root 0x{staticHash:X16} not registered", Channel.UI);
                return false;
            }

            for (int i = 0; i < childIds.Length - 1; i++)
            {
                long childHash = RedDotHash.ComputeDynamic(parentHash, childIds[i]);
                RegisterNode(childHash, parentHash);
                parentHash = childHash;
            }

            return true;
        }

        private bool TryRemoveEmptyDynamicLeaf(int nodeIndex)
        {
            if (nodeIndex == RedDotTrie.InvalidIndex || _data.GetTotalCount(nodeIndex) != 0)
                return false;

            long pathHash = _trie.GetPathHash(nodeIndex);
            if (pathHash == EmptyPathHash || _staticPathHashes.Contains(pathHash)
                || _data.HasListeners(nodeIndex) || _trie.GetChildCount(nodeIndex) != 0)
            {
                return false;
            }

            if (!_trie.TryRemoveNode(pathHash))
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
