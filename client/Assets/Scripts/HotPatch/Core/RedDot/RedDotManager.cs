using System;
using System.Collections.Generic;
using Game.Core.Internal;
using Game.Logger;

namespace Game.Core
{
    public sealed class RedDotManager : GameSingleObject<RedDotManager>
    {
        private RedDotTrie _trie;
        private RedDotDataStore _data;
        private readonly List<int> _childrenBuffer = new(8);
        private readonly HashSet<long> _staticPathHashes = new();
        private readonly Dictionary<(long parentHash, long childId), int> _dynamicKeyToIndex = new();

        private bool _initialized;
        private bool _registered;
        private bool _isRegistering;

        public RedDotTrie Trie => _trie;

        protected override void OnInit()
        {
            Initialize();
            EnsureRegistered();
        }

        protected override void OnRelease()
        {
            _trie?.Clear();
            _data?.Clear();
            _staticPathHashes.Clear();
            _dynamicKeyToIndex.Clear();
            _registered = false;
            _initialized = false;
            _trie = null;
            _data = null;
        }

        protected override void OnUpdate()
        {
        }

        public void EnsureRegistered()
        {
            Initialize();

            if (_registered || _isRegistering)
                return;

            _isRegistering = true;
            try
            {
                RedDotPathsRegistration.RegisterAll(this);
                _registered = true;
            }
            finally
            {
                _isRegistering = false;
            }
        }

        public int RegisterNode(long pathHash, long parentPathHash, bool isStatic = false)
        {
            Initialize();
            int nodeIndex = _trie.RegisterNode(pathHash, parentPathHash);
            _data.EnsureCapacity(nodeIndex);

            if (isStatic || _isRegistering)
                _staticPathHashes.Add(pathHash);

            RefreshNodeFlags(nodeIndex);
            return nodeIndex;
        }

        public void SetRedDot(long pathHash, int count, RedDotType type = RedDotType.Normal)
        {
            if (pathHash == 0L)
                return;

            if (!TryGetStaticNodeIndex(pathHash, out int nodeIndex))
            {
                GameLogger.LogWarning($"[RedDotManager] SetRedDot: pathHash=0x{pathHash:X16} not registered", Channel.UI);
                return;
            }

            SetRedDotByIndex(nodeIndex, count, type);
        }

        public RedDotState GetState(long pathHash)
        {
            if (pathHash == 0L)
                return RedDotState.Empty;

            if (!TryGetStaticNodeIndex(pathHash, out int nodeIndex))
                return new RedDotState(pathHash, 0, 0, 0);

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

        public void AddListener(long pathHash, Action<RedDotState> callback)
        {
            if (callback == null)
                return;

            if (pathHash == 0L)
            {
                callback.Invoke(RedDotState.Empty);
                return;
            }

            if (!TryGetStaticNodeIndex(pathHash, out int nodeIndex))
            {
                GameLogger.LogWarning($"[RedDotManager] AddListener: pathHash=0x{pathHash:X16} not registered", Channel.UI);
                return;
            }

            AddListenerAtIndex(nodeIndex, pathHash, callback);
        }

        public void RemoveListener(long pathHash, Action<RedDotState> callback)
        {
            if (callback == null || pathHash == 0L)
                return;

            if (!TryGetStaticNodeIndex(pathHash, out int nodeIndex))
                return;

            _data.RemoveListener(nodeIndex, callback);
        }

        public int RegisterDynamicNode(long parentHash, long childId)
        {
            EnsureRegistered();

            var key = (parentHash, childId);
            if (_dynamicKeyToIndex.TryGetValue(key, out int cached))
                return cached;

            long pathHash = RedDotHash.ComputeDynamic(parentHash, childId);
            int nodeIndex = RegisterNode(pathHash, parentHash, isStatic: false);
            _dynamicKeyToIndex[key] = nodeIndex;
            return nodeIndex;
        }

        public void SetRedDot(long parentHash, long childId, int count, RedDotType type = RedDotType.Normal)
        {
            int nodeIndex = GetOrRegisterDynamicIndex(parentHash, childId);
            SetRedDotByIndex(nodeIndex, count, type);
        }

        public int GetRedDot(long parentHash, long childId)
        {
            return TryGetDynamicNodeIndex(parentHash, childId, out int nodeIndex)
                ? _data.GetTotalCount(nodeIndex)
                : 0;
        }

        public int GetSelfRedDot(long parentHash, long childId)
        {
            return TryGetDynamicNodeIndex(parentHash, childId, out int nodeIndex)
                ? _data.GetSelfCount(nodeIndex)
                : 0;
        }

        public RedDotState GetState(long parentHash, long childId)
        {
            if (!TryGetDynamicNodeIndex(parentHash, childId, out int nodeIndex))
                return new RedDotState(RedDotHash.ComputeDynamic(parentHash, childId), 0, 0, 0);

            long pathHash = _trie.GetPathHash(nodeIndex);
            return _data.GetState(nodeIndex, pathHash);
        }

        public void ClearNode(long parentHash, long childId)
        {
            if (!TryGetDynamicNodeIndex(parentHash, childId, out int nodeIndex))
                return;

            ClearNodeRecursive(_trie.GetPathHash(nodeIndex));
        }

        public void AddListener(long parentHash, long childId, Action<RedDotState> callback)
        {
            if (callback == null)
                return;

            int nodeIndex = GetOrRegisterDynamicIndex(parentHash, childId);
            long pathHash = _trie.GetPathHash(nodeIndex);
            AddListenerAtIndex(nodeIndex, pathHash, callback);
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
            if (pathHash == 0L)
                return;

            SetRedDot(pathHash, 0);
        }

        public void ClearNodeRecursive(long pathHash)
        {
            if (pathHash == 0L)
                return;

            EnsureRegistered();

            int nodeIndex = _trie.FindIndex(pathHash);
            if (nodeIndex == RedDotTrie.InvalidIndex)
                return;

            _trie.GetChildren(nodeIndex, _childrenBuffer);
            for (int i = _childrenBuffer.Count - 1; i >= 0; i--)
            {
                long childHash = _trie.GetPathHash(_childrenBuffer[i]);
                ClearNodeRecursive(childHash);
            }

            if (_staticPathHashes.Contains(pathHash))
                SetRedDot(pathHash, 0);
            else if (!RemoveDynamicLeafNode(pathHash))
                SetRedDot(pathHash, 0);
        }

        public bool RemoveDynamicLeafNode(long pathHash)
        {
            if (pathHash == 0L || _staticPathHashes.Contains(pathHash))
                return false;

            EnsureRegistered();

            int nodeIndex = _trie.FindIndex(pathHash);
            if (nodeIndex == RedDotTrie.InvalidIndex)
                return false;

            if (_data.HasListeners(nodeIndex) || _trie.GetChildCount(nodeIndex) != 0)
                return false;

            SetRedDot(pathHash, 0);
            if (!_trie.TryRemoveNode(pathHash))
                return false;

            _data.ResetNode(nodeIndex);
            RemoveDynamicKeyForIndex(nodeIndex);
            return true;
        }

        private void Initialize()
        {
            if (_initialized)
                return;

            _trie = new RedDotTrie();
            _data = new RedDotDataStore();
            _initialized = true;
        }

        private bool TryGetStaticNodeIndex(long pathHash, out int nodeIndex)
        {
            nodeIndex = RedDotTrie.InvalidIndex;
            if (pathHash == 0L)
                return false;

            EnsureRegistered();
            nodeIndex = _trie.FindIndex(pathHash);
            return nodeIndex != RedDotTrie.InvalidIndex;
        }

        private bool TryGetDynamicNodeIndex(long parentHash, long childId, out int nodeIndex)
        {
            EnsureRegistered();

            if (_dynamicKeyToIndex.TryGetValue((parentHash, childId), out nodeIndex))
                return true;

            nodeIndex = _trie.FindIndex(RedDotHash.ComputeDynamic(parentHash, childId));
            return nodeIndex != RedDotTrie.InvalidIndex;
        }

        private int GetOrRegisterDynamicIndex(long parentHash, long childId)
        {
            EnsureRegistered();

            if (TryGetDynamicNodeIndex(parentHash, childId, out int nodeIndex))
                return nodeIndex;

            return RegisterDynamicNode(parentHash, childId);
        }

        private void SetRedDotByIndex(int nodeIndex, int count, RedDotType type)
        {
            if (count < 0)
            {
                GameLogger.LogWarning($"[RedDotManager] SetRedDot: count={count} < 0, clamped to 0", Channel.UI);
                count = 0;
            }

            int delta = _data.SetSelfCount(nodeIndex, count);
            RedDotType selfType = count > 0 ? type : 0;
            bool selfTypeChanged = _data.SetSelfTypeFlag(nodeIndex, selfType);
            bool totalTypeChanged = RefreshNodeFlags(nodeIndex);

            if (delta != 0 || selfTypeChanged || totalTypeChanged)
                NotifyNode(nodeIndex);

            int current = _trie.GetParentIndex(nodeIndex);
            while (current != RedDotTrie.InvalidIndex)
            {
                bool totalChanged = _data.AddDeltaToTotal(current, delta);
                bool flagsChanged = RefreshNodeFlags(current);
                if (totalChanged || flagsChanged)
                    NotifyNode(current);

                current = _trie.GetParentIndex(current);
            }
        }

        private bool RefreshNodeFlags(int nodeIndex)
        {
            RedDotType flags = _data.GetSelfTypeFlag(nodeIndex);
            _trie.GetChildren(nodeIndex, _childrenBuffer);

            for (int i = 0; i < _childrenBuffer.Count; i++)
                flags |= _data.GetTypeFlags(_childrenBuffer[i]);

            return _data.SetTypeFlags(nodeIndex, flags);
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

            try
            {
                callback.Invoke(_data.GetState(nodeIndex, pathHash));
            }
            catch (Exception ex)
            {
                GameLogger.LogError($"[RedDotManager] AddListener initial callback error: {ex}", Channel.UI);
            }
        }

        private void RemoveDynamicKeyForIndex(int nodeIndex)
        {
            foreach (KeyValuePair<(long parentHash, long childId), int> pair in _dynamicKeyToIndex)
            {
                if (pair.Value != nodeIndex)
                    continue;

                _dynamicKeyToIndex.Remove(pair.Key);
                return;
            }
        }
    }
}
