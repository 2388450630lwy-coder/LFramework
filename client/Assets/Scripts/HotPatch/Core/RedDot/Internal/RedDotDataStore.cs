using System;
using System.Buffers;
using System.Collections.Generic;
using Game.Logger;

namespace Game.Core.Internal
{
    public sealed class RedDotDataStore
    {
        private const int DefaultCapacity = 1024;
        private const int GrowthFactor = 2;
        private const int TypeBitCount = RedDotTypeHelper.TypeBitCount;
        private const int ListenerListCapacity = 2;

        private int[] _selfCounts;
        private int[] _totalCounts;
        private int[] _selfNumberCounts;
        private int[] _totalNumberCounts;
        private RedDotType[] _selfTypeFlags;
        private RedDotType[] _totalTypeFlags;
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
            if (!IsValidIndex(nodeIndex))
                return 0;

            return _selfCounts[nodeIndex];
        }

        public int GetTotalCount(int nodeIndex)
        {
            if (!IsValidIndex(nodeIndex))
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
            if (!IsValidIndex(nodeIndex))
                return RedDotType.None;

            return _totalTypeFlags[nodeIndex];
        }

        public RedDotType GetHighestType(int nodeIndex, long pathHash)
        {
            RedDotType flags = GetTypeFlags(nodeIndex);
            if (flags == RedDotType.None)
                return RedDotType.None;

            RedDotType[] order = RedDotTypeHelper.GetPriorityOrder(pathHash);
            for (int i = 0; i < order.Length; i++)
            {
                RedDotType type = order[i];
                if ((flags & type) == type)
                    return type;
            }

            return RedDotType.None;
        }

        public RedDotState GetState(int nodeIndex, long pathHash)
        {
            if (!IsValidIndex(nodeIndex))
                return new RedDotState(pathHash, 0, 0, 0, RedDotType.None);

            return new RedDotState(pathHash, _selfCounts[nodeIndex], _totalCounts[nodeIndex],
                _totalNumberCounts[nodeIndex], GetHighestType(nodeIndex, pathHash));
        }

        public void AddListener(int nodeIndex, Action<RedDotState> callback)
        {
            if (callback == null)
                return;

            EnsureCapacity(nodeIndex);

            if (_listeners[nodeIndex] == null)
                _listeners[nodeIndex] = new List<Action<RedDotState>>(ListenerListCapacity);

            List<Action<RedDotState>> list = _listeners[nodeIndex];
            if (!list.Contains(callback))
                list.Add(callback);
        }

        public void RemoveListener(int nodeIndex, Action<RedDotState> callback)
        {
            if (callback == null || !IsValidIndex(nodeIndex))
                return;

            _listeners[nodeIndex]?.Remove(callback);
        }

        public void NotifyListeners(int nodeIndex, RedDotState state)
        {
            if (!IsValidIndex(nodeIndex))
                return;

            List<Action<RedDotState>> list = _listeners[nodeIndex];
            if (list == null || list.Count == 0)
                return;

            int count = list.Count;
            Action<RedDotState>[] snapshot = ArrayPool<Action<RedDotState>>.Shared.Rent(count);
            list.CopyTo(snapshot, 0);
            try
            {
                for (int i = 0; i < count; i++)
                {
                    if (!ReferenceEquals(_listeners[nodeIndex], list))
                        break;

                    Action<RedDotState> callback = snapshot[i];
                    if (!list.Contains(callback))
                        continue;

                    try
                    {
                        callback.Invoke(state);
                    }
                    catch (Exception error)
                    {
                        GameLogger.LogError($"[RedDotDataStore] NotifyListeners failed. PathHash=0x{state.PathHash:X16}, "
                            + $"Error={error}", Channel.UI);
                    }
                }
            }
            finally
            {
                ArrayPool<Action<RedDotState>>.Shared.Return(snapshot, true);
            }
        }

        public bool HasListeners(int nodeIndex)
        {
            if (!IsValidIndex(nodeIndex))
                return false;

            List<Action<RedDotState>> list = _listeners[nodeIndex];
            return list != null && list.Count > 0;
        }

        public int ListenerCount(int nodeIndex)
        {
            if (!IsValidIndex(nodeIndex))
                return 0;

            return _listeners[nodeIndex]?.Count ?? 0;
        }

        public void ResetNode(int nodeIndex)
        {
            if (!IsValidIndex(nodeIndex))
                return;

            _selfCounts[nodeIndex] = 0;
            _totalCounts[nodeIndex] = 0;
            _selfNumberCounts[nodeIndex] = 0;
            _totalNumberCounts[nodeIndex] = 0;
            _selfTypeFlags[nodeIndex] = RedDotType.None;
            _totalTypeFlags[nodeIndex] = RedDotType.None;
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
                _listeners[i]?.Clear();
        }

        private bool IsValidIndex(int nodeIndex)
        {
            return nodeIndex >= 0 && nodeIndex < _capacity;
        }
    }
}
