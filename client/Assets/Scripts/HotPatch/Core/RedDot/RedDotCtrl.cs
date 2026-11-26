using System;
using System.Collections.Generic;
using Game.Core.Internal;
using Game.Logger;

namespace Game.Core
{
    public sealed class RedDotCtrl : GameController<RedDotCtrl>
    {
        private const long EmptyPathHash = 0L;
        private const int ChildrenBufferCapacity = 8;
        private const int SubtreePathCapacity = 16;

        private RedDotTrie _trie;
        private RedDotDataStore _data;
        private readonly List<int> _childrenBuffer = new(ChildrenBufferCapacity);
        private readonly List<long> _subtreePaths = new(SubtreePathCapacity);
        private readonly HashSet<long> _staticPathHashes = new();

        private bool _isInitialized;
        private bool _isRegistered;

        public RedDotTrie Trie => _trie;

        protected override void OnInit()
        {
            Initialize();
            EnsureRegistered();
        }

        protected override void OnDispose()
        {
            _trie?.Clear();
            _data?.Clear();
            _staticPathHashes.Clear();
            _subtreePaths.Clear();
            _isRegistered = false;
            _isInitialized = false;
            _trie = null;
            _data = null;
        }

        public void EnsureRegistered()
        {
            Initialize();

            if (_isRegistered)
                return;

            RedDotPathsRegistration.RegisterAll(this);
            _isRegistered = true;
        }

        public int RegisterNode(long pathHash, long parentPathHash, bool isStatic = false)
        {
            Initialize();
            int nodeIndex = _trie.RegisterNode(pathHash, parentPathHash);
            _data.EnsureCapacity(nodeIndex);

            if (isStatic)
                _staticPathHashes.Add(pathHash);

            return nodeIndex;
        }

        public void SetRedDot(long pathHash, int count, RedDotType type = RedDotType.Normal)
        {
            if (pathHash == EmptyPathHash)
                return;

            if (!TryGetStaticNodeIndex(pathHash, out int nodeIndex))
            {
                GameLogger.LogWarning($"[RedDotCtrl] SetRedDot: pathHash=0x{pathHash:X16} not registered", Channel.UI);
                return;
            }

            SetRedDotByIndex(nodeIndex, count, type);
        }

        public RedDotState GetState(long pathHash)
        {
            if (pathHash == EmptyPathHash)
                return RedDotState.Empty;

            if (!TryGetStaticNodeIndex(pathHash, out int nodeIndex))
                return new RedDotState(pathHash, 0, 0, 0, RedDotType.None);

            return _data.GetState(nodeIndex, pathHash);
        }

        public int GetRedDot(long pathHash)
        {
            if (!TryGetStaticNodeIndex(pathHash, out int nodeIndex))
                return 0;

            return _data.GetTotalCount(nodeIndex);
        }

        public int GetSelfRedDot(long pathHash)
        {
            if (!TryGetStaticNodeIndex(pathHash, out int nodeIndex))
                return 0;

            return _data.GetSelfCount(nodeIndex);
        }

        public bool AddListener(long pathHash, Action<RedDotState> callback)
        {
            if (callback == null)
                return false;

            if (pathHash == EmptyPathHash)
            {
                callback.Invoke(RedDotState.Empty);
                return false;
            }

            if (!TryGetStaticNodeIndex(pathHash, out int nodeIndex))
            {
                GameLogger.LogWarning($"[RedDotCtrl] AddListener: pathHash=0x{pathHash:X16} not registered",
                    Channel.UI);
                return false;
            }

            AddListenerAtIndex(nodeIndex, pathHash, callback);
            return true;
        }

        public void RemoveListener(long pathHash, Action<RedDotState> callback)
        {
            if (callback == null || pathHash == EmptyPathHash)
                return;

            if (!TryGetStaticNodeIndex(pathHash, out int nodeIndex))
                return;

            _data.RemoveListener(nodeIndex, callback);
        }

        public int RegisterDynamicNode(long parentHash, long childId)
        {
            EnsureRegistered();
            long pathHash = RedDotHash.ComputeDynamic(parentHash, childId);
            return RegisterNode(pathHash, parentHash);
        }

        public void SetRedDot(long parentHash, long childId, int count, RedDotType type = RedDotType.Normal)
        {
            int nodeIndex = RegisterDynamicNode(parentHash, childId);
            SetRedDotByIndex(nodeIndex, count, type);
        }

        public void SetDynamicRedDot(long staticHash, int count, params long[] childIds)
        {
            if (childIds == null || childIds.Length == 0)
                return;

            if (TryRegisterDynamicParents(staticHash, childIds, out long parentHash))
                SetRedDot(parentHash, childIds[childIds.Length - 1], count);
        }

        public int GetRedDot(long parentHash, long childId)
        {
            if (!TryGetDynamicNodeIndex(parentHash, childId, out int nodeIndex))
                return 0;

            return _data.GetTotalCount(nodeIndex);
        }

        public int GetSelfRedDot(long parentHash, long childId)
        {
            if (!TryGetDynamicNodeIndex(parentHash, childId, out int nodeIndex))
                return 0;

            return _data.GetSelfCount(nodeIndex);
        }

        public RedDotState GetState(long parentHash, long childId)
        {
            if (!TryGetDynamicNodeIndex(parentHash, childId, out int nodeIndex))
                return new RedDotState(RedDotHash.ComputeDynamic(parentHash, childId), 0, 0, 0, RedDotType.None);

            long pathHash = _trie.GetPathHash(nodeIndex);
            return _data.GetState(nodeIndex, pathHash);
        }

        public void ClearNode(long parentHash, long childId)
        {
            if (!TryGetDynamicNodeIndex(parentHash, childId, out int nodeIndex))
                return;

            ClearNodeRecursive(_trie.GetPathHash(nodeIndex));
        }

        public bool AddListener(long parentHash, long childId, Action<RedDotState> callback)
        {
            if (callback == null)
                return false;

            int nodeIndex = RegisterDynamicNode(parentHash, childId);
            long pathHash = _trie.GetPathHash(nodeIndex);
            AddListenerAtIndex(nodeIndex, pathHash, callback);
            return true;
        }

        public void RemoveListener(long parentHash, long childId, Action<RedDotState> callback)
        {
            if (callback == null)
                return;

            if (!TryGetDynamicNodeIndex(parentHash, childId, out int nodeIndex))
                return;

            _data.RemoveListener(nodeIndex, callback);
        }

        public void ClearNode(long pathHash)
        {
            if (pathHash == EmptyPathHash)
                return;

            SetRedDot(pathHash, 0);
        }

        public void ClearNodeRecursive(long pathHash)
        {
            if (pathHash == EmptyPathHash)
                return;

            EnsureRegistered();

            if (_trie.FindIndex(pathHash) == RedDotTrie.InvalidIndex)
                return;

            int start = _subtreePaths.Count;
            _subtreePaths.Add(pathHash);
            try
            {
                for (int i = start; i < _subtreePaths.Count; i++)
                {
                    _trie.GetChildren(_trie.FindIndex(_subtreePaths[i]), _childrenBuffer);
                    foreach (int childIndex in _childrenBuffer)
                        _subtreePaths.Add(_trie.GetPathHash(childIndex));
                }

                int end = _subtreePaths.Count;
                for (int i = end - 1; i >= start; i--)
                {
                    int index = _trie.FindIndex(_subtreePaths[i]);
                    if (index != RedDotTrie.InvalidIndex && !TryRemoveDynamicLeaf(index))
                        SetRedDotByIndex(index, 0, RedDotType.Normal);
                }
            }
            finally
            {
                _subtreePaths.RemoveRange(start, _subtreePaths.Count - start);
            }
        }

        public bool RemoveDynamicLeafNode(long pathHash)
        {
            if (pathHash == EmptyPathHash)
                return false;

            EnsureRegistered();

            int nodeIndex = _trie.FindIndex(pathHash);
            return nodeIndex != RedDotTrie.InvalidIndex && TryRemoveDynamicLeaf(nodeIndex);
        }

        internal bool TryRegisterDynamicParents(long staticHash, long[] childIds, out long parentHash)
        {
            parentHash = staticHash;
            if (!TryGetStaticNodeIndex(staticHash, out _))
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

        private void Initialize()
        {
            if (_isInitialized)
                return;

            _trie = new RedDotTrie();
            _data = new RedDotDataStore();
            _isInitialized = true;
        }

        private bool TryGetStaticNodeIndex(long pathHash, out int nodeIndex)
        {
            nodeIndex = RedDotTrie.InvalidIndex;
            if (pathHash == EmptyPathHash)
                return false;

            EnsureRegistered();
            nodeIndex = _trie.FindIndex(pathHash);
            return nodeIndex != RedDotTrie.InvalidIndex;
        }

        private bool TryGetDynamicNodeIndex(long parentHash, long childId, out int nodeIndex)
        {
            EnsureRegistered();
            nodeIndex = _trie.FindIndex(RedDotHash.ComputeDynamic(parentHash, childId));
            return nodeIndex != RedDotTrie.InvalidIndex;
        }

        private bool TryRemoveDynamicLeaf(int nodeIndex)
        {
            long pathHash = _trie.GetPathHash(nodeIndex);
            if (_staticPathHashes.Contains(pathHash) || _data.HasListeners(nodeIndex)
                || _trie.GetChildCount(nodeIndex) != 0)
                return false;

            SetRedDotByIndex(nodeIndex, 0, RedDotType.Normal);
            if (!_trie.TryRemoveNode(pathHash))
                return false;

            _data.ResetNode(nodeIndex);
            return true;
        }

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

            NotifyNode(nodeIndex);
            PropagateToAncestors(nodeIndex, delta, numberDelta, oldFlags, newFlags);
        }

        private void PropagateToAncestors(int nodeIndex, int delta, int numberDelta, RedDotType oldChildFlags, RedDotType newChildFlags)
        {
            int current = _trie.GetParentIndex(nodeIndex);
            while (current != RedDotTrie.InvalidIndex)
            {
                RedDotType oldFlags = _data.GetTypeFlags(current);
                _data.AddDeltaToTotal(current, delta, numberDelta);
                _data.ApplyChildFlagsChange(current, oldChildFlags, newChildFlags);
                RedDotType newFlags = _data.RefreshTypeFlags(current);
                if (delta == 0 && numberDelta == 0 && oldFlags == newFlags)
                    return;

                NotifyNode(current);
                oldChildFlags = oldFlags;
                newChildFlags = newFlags;
                current = _trie.GetParentIndex(current);
            }
        }

        private void NotifyNode(int nodeIndex)
        {
            long pathHash = _trie.GetPathHash(nodeIndex);
            RedDotState state = _data.GetState(nodeIndex, pathHash);
            _data.NotifyListeners(nodeIndex, state);
        }

        private void AddListenerAtIndex(int nodeIndex, long pathHash, Action<RedDotState> callback)
        {
            _data.AddListener(nodeIndex, callback);
            callback.Invoke(_data.GetState(nodeIndex, pathHash));
        }
    }
}
