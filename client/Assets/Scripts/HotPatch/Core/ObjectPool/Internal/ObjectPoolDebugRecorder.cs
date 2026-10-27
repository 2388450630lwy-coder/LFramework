using System.Collections.Generic;
using UnityEngine;

namespace Game.Core.Internal
{
    internal sealed class ObjectPoolDebugRecorder
    {
        private const int MaxOperationHistoryCount = 128;

        private readonly List<ObjectPoolOperationRecord> _operationHistory = new();

        public IReadOnlyList<ObjectPoolOperationRecord> OperationHistory => _operationHistory;

        public void RecordOperation(string poolName, string operation)
        {
            _operationHistory.Add(new ObjectPoolOperationRecord
            {
                PoolName = poolName,
                Operation = operation,
                Time = Time.realtimeSinceStartup,
            });

            if (_operationHistory.Count > MaxOperationHistoryCount)
                _operationHistory.RemoveAt(0);
        }

        public void Clear()
        {
            _operationHistory.Clear();
        }
    }
}
