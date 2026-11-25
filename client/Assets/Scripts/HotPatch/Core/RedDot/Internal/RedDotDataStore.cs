using System;
using System.Collections.Generic;

namespace Game.Core.Internal
{
    public class RedDotDataStore
    {
        private const int DefaultCapacity = 1024;
        private const int GrowthFactor = 2;

        private int[] _selfCounts;
        private int[] _totalCounts;
        private RedDotType[] _selfTypeFlags;
        private RedDotType[] _totalTypeFlags;
        private List<Action<RedDotState>>[] _listeners;
        private int _capacity;

        public RedDotDataStore(int initialCapacity = DefaultCapacity)
        {
            _capacity = initialCapacity;
            _selfCounts = new int[_capacity];
            _totalCounts = new int[_capacity];
            _selfTypeFlags = new RedDotType[_capacity];
            _totalTypeFlags = new RedDotType[_capacity];
            _listeners = new List<Action<RedDotState>>[_capacity];
        }

        public void EnsureCapacity(int requiredIndex)
        {
            if (requiredIndex < _capacity)
                return;

            int newCapacity = _capacity;
            while (newCapacity <= requiredIndex)
                newCapacity *= GrowthFactor;

            Array.Resize(ref _selfCounts, newCapacity);
            Array.Resize(ref _totalCounts, newCapacity);
            Array.Resize(ref _selfTypeFlags, newCapacity);
            Array.Resize(ref _totalTypeFlags, newCapacity);
            Array.Resize(ref _listeners, newCapacity);
            _capacity = newCapacity;
        }

        /// <summary>设置自身计数，返回 delta（用于祖先链上溯）</summary>
        public int SetSelfCount(int nodeIndex, int count)
        {
            EnsureCapacity(nodeIndex);
            int oldSelf = _selfCounts[nodeIndex];

            if (oldSelf == count)
                return 0;

            int delta = count - oldSelf;
            _selfCounts[nodeIndex] = count;
            _totalCounts[nodeIndex] += delta;
            return delta;
        }

        public int GetSelfCount(int nodeIndex)
        {
            if (nodeIndex < 0 || nodeIndex >= _capacity)
                return 0;

            return _selfCounts[nodeIndex];
        }

        public int GetTotalCount(int nodeIndex)
        {
            if (nodeIndex < 0 || nodeIndex >= _capacity)
                return 0;

            return _totalCounts[nodeIndex];
        }

        public bool AddDeltaToTotal(int nodeIndex, int delta)
        {
            if (delta == 0)
                return false;

            EnsureCapacity(nodeIndex);
            int oldTotal = _totalCounts[nodeIndex];
            _totalCounts[nodeIndex] += delta;
            return oldTotal != _totalCounts[nodeIndex];
        }

        public bool SetSelfTypeFlag(int nodeIndex, RedDotType type)
        {
            EnsureCapacity(nodeIndex);
            RedDotType oldType = _selfTypeFlags[nodeIndex];

            if (oldType == type)
                return false;

            _selfTypeFlags[nodeIndex] = type;
            return true;
        }

        public RedDotType GetSelfTypeFlag(int nodeIndex)
        {
            if (nodeIndex < 0 || nodeIndex >= _capacity)
                return 0;

            return _selfTypeFlags[nodeIndex];
        }

        public bool SetTypeFlags(int nodeIndex, RedDotType flags)
        {
            EnsureCapacity(nodeIndex);
            RedDotType oldFlags = _totalTypeFlags[nodeIndex];

            if (oldFlags == flags)
                return false;

            _totalTypeFlags[nodeIndex] = flags;
            return true;
        }

        public RedDotType GetTypeFlags(int nodeIndex)
        {
            if (nodeIndex < 0 || nodeIndex >= _capacity)
                return 0;

            return _totalTypeFlags[nodeIndex];
        }

        public RedDotType GetHighestType(int nodeIndex)
        {
            RedDotType flags = GetTypeFlags(nodeIndex);
            if (flags == 0)
                return 0;

            for (int i = 0; i < RedDotTypeHelper.PriorityOrder.Length; i++)
            {
                RedDotType type = RedDotTypeHelper.PriorityOrder[i];
                if ((flags & type) == type)
                    return type;
            }

            return 0;
        }

        public RedDotState GetState(int nodeIndex, long pathHash)
        {
            if (nodeIndex < 0 || nodeIndex >= _capacity)
                return new RedDotState(pathHash, 0, 0, 0);

            return new RedDotState(pathHash, _selfCounts[nodeIndex], _totalCounts[nodeIndex], GetHighestType(nodeIndex));
        }

        public void AddListener(int nodeIndex, Action<RedDotState> callback)
        {
            if (callback == null)
                return;

            EnsureCapacity(nodeIndex);

            if (_listeners[nodeIndex] == null)
                _listeners[nodeIndex] = new List<Action<RedDotState>>(2);

            List<Action<RedDotState>> list = _listeners[nodeIndex];
            if (!list.Contains(callback))
                list.Add(callback);
        }

        public void RemoveListener(int nodeIndex, Action<RedDotState> callback)
        {
            if (callback == null)
                return;

            if (nodeIndex < 0 || nodeIndex >= _capacity)
                return;

            List<Action<RedDotState>> list = _listeners[nodeIndex];
            if (list != null)
            {
                list.Remove(callback);
                if (list.Count == 0)
                    _listeners[nodeIndex] = null;
            }
        }

        /// <summary>通知节点所有监听器（反向遍历，安全处理自注销）</summary>
        public void NotifyListeners(int nodeIndex, RedDotState state)
        {
            if (nodeIndex < 0 || nodeIndex >= _capacity)
                return;

            List<Action<RedDotState>> list = _listeners[nodeIndex];
            if (list == null || list.Count == 0)
                return;

            for (int i = list.Count - 1; i >= 0; i--)
                list[i]?.Invoke(state);
        }

        public bool HasListeners(int nodeIndex)
        {
            if (nodeIndex < 0 || nodeIndex >= _capacity)
                return false;

            return _listeners[nodeIndex] != null && _listeners[nodeIndex].Count > 0;
        }

        public int ListenerCount(int nodeIndex)
        {
            if (nodeIndex < 0 || nodeIndex >= _capacity)
                return 0;

            return _listeners[nodeIndex]?.Count ?? 0;
        }

        public void ResetNode(int nodeIndex)
        {
            if (nodeIndex < 0 || nodeIndex >= _capacity)
                return;

            _selfCounts[nodeIndex] = 0;
            _totalCounts[nodeIndex] = 0;
            _selfTypeFlags[nodeIndex] = 0;
            _totalTypeFlags[nodeIndex] = 0;
            _listeners[nodeIndex]?.Clear();
            _listeners[nodeIndex] = null;
        }

        public void Clear()
        {
            Array.Clear(_selfCounts, 0, _capacity);
            Array.Clear(_totalCounts, 0, _capacity);
            Array.Clear(_selfTypeFlags, 0, _capacity);
            Array.Clear(_totalTypeFlags, 0, _capacity);
            for (int i = 0; i < _capacity; i++)
            {
                _listeners[i]?.Clear();
                _listeners[i] = null;
            }
        }
    }
}
