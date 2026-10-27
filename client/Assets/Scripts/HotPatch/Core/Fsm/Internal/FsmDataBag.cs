using System.Collections.Generic;

namespace Game.Core.Internal
{
    internal sealed class FsmDataBag
    {
        private readonly Dictionary<string, object> _dataMap = new();

        public void Set(string key, object data)
        {
            if (string.IsNullOrEmpty(key))
                return;

            _dataMap[key] = data;
        }

        public bool TryGet<T>(string key, out T data)
        {
            data = default;

            if (string.IsNullOrEmpty(key))
                return false;

            if (!_dataMap.TryGetValue(key, out object value) || value == null)
                return false;

            if (value is not T typed)
                return false;

            data = typed;
            return true;
        }

        public bool Has(string key)
        {
            if (string.IsNullOrEmpty(key))
                return false;

            return _dataMap.ContainsKey(key);
        }

        public bool Remove(string key)
        {
            if (string.IsNullOrEmpty(key))
                return false;

            return _dataMap.Remove(key);
        }

        public void Clear()
        {
            _dataMap.Clear();
        }
    }
}
