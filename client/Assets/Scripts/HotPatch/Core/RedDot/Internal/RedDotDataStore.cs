using System;
using System.Buffers;
using System.Collections.Generic;

namespace Game.Core.Internal
{
    public class RedDotDataStore
    {
        private const int DefaultCapacity = 1024;
        private const int GrowthFactor = 2;
        private const int TypeBitCount = RedDotTypeHelper.TypeBitCount;

        private int[] _selfCounts;
        private int[] _totalCounts;
        private int[] _selfNumberCounts;
        private int[] _totalNumberCounts;
        private RedDotType[] _selfTypeFlags;
        private RedDotType[] _totalTypeFlags;
        // 按类型位统计"总类型含该位"的子节点数，父节点类型可增量更新，不必遍历全部子节点。
        private int[] _childTypeCounts;
        private List<Action<RedDotState>>[] _listeners;
        private int _capacity;

        public RedDotDataStore(int initialCapacity = DefaultCapacity)
        {
            _capacity = initialCapacity;
            _selfCounts = new int[_capacity];
            _totalCounts = new int[_capacity];
            _selfNumberCounts = new int[_capacity];
            _totalNumberCounts = new int[_capacity];
            _selfTypeFlags = new RedDotType[_capacity];
            _totalTypeFlags = new RedDotType[_capacity];
            _childTypeCounts = new int[_capacity * TypeBitCount];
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
            Array.Resize(ref _selfNumberCounts, newCapacity);
            Array.Resize(ref _totalNumberCounts, newCapacity);
            Array.Resize(ref _selfTypeFlags, newCapacity);
            Array.Resize(ref _totalTypeFlags, newCapacity);
            Array.Resize(ref _childTypeCounts, newCapacity * TypeBitCount);
            Array.Resize(ref _listeners, newCapacity);
            _capacity = newCapacity;
        }

        /// <summary>设置自身计数与类型，返回总数 delta；numberDelta 为 Number 类型计数的 delta。</summary>
        public int SetSelf(int nodeIndex, int count, RedDotType type, out int numberDelta)
        {
            EnsureCapacity(nodeIndex);
            RedDotType selfType = count > 0 ? type : RedDotType.None;
            int numberCount = (selfType & RedDotType.Number) != 0 ? count : 0;

            numberDelta = numberCount - _selfNumberCounts[nodeIndex];
            _selfNumberCounts[nodeIndex] = numberCount;
            _totalNumberCounts[nodeIndex] += numberDelta;

            int delta = count - _selfCounts[nodeIndex];
            _selfCounts[nodeIndex] = count;
            _totalCounts[nodeIndex] += delta;
            _selfTypeFlags[nodeIndex] = selfType;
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

        public void AddDeltaToTotal(int nodeIndex, int delta, int numberDelta)
        {
            _totalCounts[nodeIndex] += delta;
            _totalNumberCounts[nodeIndex] += numberDelta;
        }

        public void ApplyChildFlagsChange(int nodeIndex, RedDotType oldChildFlags, RedDotType newChildFlags)
        {
            RedDotType changedFlags = oldChildFlags ^ newChildFlags;
            int offset = nodeIndex * TypeBitCount;
            for (int bit = 0; bit < TypeBitCount; bit++)
            {
                RedDotType type = (RedDotType)(1 << bit);
                if ((changedFlags & type) == 0)
                    continue;

                _childTypeCounts[offset + bit] += (newChildFlags & type) != 0 ? 1 : -1;
            }
        }

        /// <summary>按自身类型和子节点类型计数重算总类型，返回新的总类型。</summary>
        public RedDotType RefreshTypeFlags(int nodeIndex)
        {
            RedDotType flags = _selfTypeFlags[nodeIndex];
            int offset = nodeIndex * TypeBitCount;
            for (int bit = 0; bit < TypeBitCount; bit++)
            {
                if (_childTypeCounts[offset + bit] > 0)
                    flags |= (RedDotType)(1 << bit);
            }

            _totalTypeFlags[nodeIndex] = flags;
            return flags;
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
                return new RedDotState(pathHash, 0, 0, 0, RedDotType.None);

            return new RedDotState(pathHash, _selfCounts[nodeIndex], _totalCounts[nodeIndex],
                _totalNumberCounts[nodeIndex], GetHighestType(nodeIndex));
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

        public void NotifyListeners(int nodeIndex, RedDotState state)
        {
            if (nodeIndex < 0 || nodeIndex >= _capacity)
                return;

            List<Action<RedDotState>> list = _listeners[nodeIndex];
            if (list == null || list.Count == 0)
                return;

            // 回调可能一次注销同节点的多个监听，遍历快照并跳过已注销的回调。
            int count = list.Count;
            Action<RedDotState>[] snapshot = ArrayPool<Action<RedDotState>>.Shared.Rent(count);
            list.CopyTo(snapshot, 0);
            try
            {
                for (int i = 0; i < count; i++)
                {
                    Action<RedDotState> callback = snapshot[i];
                    if (_listeners[nodeIndex]?.Contains(callback) == true)
                        callback.Invoke(state);
                }
            }
            finally
            {
                ArrayPool<Action<RedDotState>>.Shared.Return(snapshot, true);
            }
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
            _selfNumberCounts[nodeIndex] = 0;
            _totalNumberCounts[nodeIndex] = 0;
            _selfTypeFlags[nodeIndex] = 0;
            _totalTypeFlags[nodeIndex] = 0;
            Array.Clear(_childTypeCounts, nodeIndex * TypeBitCount, TypeBitCount);
            _listeners[nodeIndex]?.Clear();
            _listeners[nodeIndex] = null;
        }

        public void Clear()
        {
            Array.Clear(_selfCounts, 0, _capacity);
            Array.Clear(_totalCounts, 0, _capacity);
            Array.Clear(_selfNumberCounts, 0, _capacity);
            Array.Clear(_totalNumberCounts, 0, _capacity);
            Array.Clear(_selfTypeFlags, 0, _capacity);
            Array.Clear(_totalTypeFlags, 0, _capacity);
            Array.Clear(_childTypeCounts, 0, _childTypeCounts.Length);
            for (int i = 0; i < _capacity; i++)
            {
                _listeners[i]?.Clear();
                _listeners[i] = null;
            }
        }
    }
}
