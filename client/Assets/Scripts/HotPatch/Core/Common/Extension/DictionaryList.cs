using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// 按插入顺序维护键值；字典负责查找，列表负责顺序与下标访问。
    /// </summary>
    public class DictionaryList<TKey, TValue>
    {
        private Dictionary<TKey, TValue> _dictionary;
        private List<TKey> _keyList;
        private List<TValue> _valueList;

        public int Count => _dictionary.Count;

        public IReadOnlyList<TKey> Keys => _keyList;

        public IReadOnlyList<TValue> Values => _valueList;

        public TValue this[TKey key]
        {
            get => GetValue(key);
            set => Add(key, value);
        }

        public DictionaryList() : this(0) {}

        public DictionaryList(int capacity)
        {
            _dictionary = new Dictionary<TKey, TValue>(capacity);
            _keyList = new List<TKey>(capacity);
            _valueList = new List<TValue>(capacity);
        }

        /// <summary>在指定下标插入；键已存在则忽略。</summary>
        public void Insert(int index, TKey key, TValue value)
        {
            if (_dictionary.ContainsKey(key))
                return;

            _dictionary.Add(key, value);
            _keyList.Insert(index, key);
            _valueList.Insert(index, value);
        }

        /// <summary>追加或更新键值（键已存在则更新）。</summary>
        public void Add(TKey key, TValue value)
        {
            if (_dictionary.ContainsKey(key))
            {
                UpdateValue(key, value);
                return;
            }

            _dictionary.Add(key, value);
            _keyList.Add(key);
            _valueList.Add(value);
        }

        /// <summary>更新已有键的值；键不存在则忽略。</summary>
        public void UpdateValue(TKey key, TValue value)
        {
            if (!TryGetListIndex(key, out int index))
                return;

            _dictionary[key] = value;
            _valueList[index] = value;
        }

        public bool Remove(TKey key)
        {
            if (!TryGetListIndex(key, out int index))
                return false;

            _dictionary.Remove(key);
            _keyList.RemoveAt(index);
            _valueList.RemoveAt(index);
            return true;
        }

        public bool RemoveAt(int index)
        {
            if (index < 0 || index >= _keyList.Count)
                return false;

            TKey key = _keyList[index];
            _dictionary.Remove(key);
            _keyList.RemoveAt(index);
            _valueList.RemoveAt(index);
            return true;
        }

        public void Clear()
        {
            _dictionary.Clear();
            _keyList.Clear();
            _valueList.Clear();
        }

        public bool HasKey(TKey key)
        {
            return _dictionary.ContainsKey(key);
        }

        public bool TryGetValue(TKey key, out TValue value)
        {
            return _dictionary.TryGetValue(key, out value);
        }

        public TValue GetValue(TKey key)
        {
            _dictionary.TryGetValue(key, out TValue value);
            return value;
        }

        public TKey GetKeyAt(int index)
        {
            if (index < 0 || index >= _keyList.Count)
                return default;

            return _keyList[index];
        }

        public TValue GetValueAt(int index)
        {
            if (index < 0 || index >= _valueList.Count)
                return default;

            return _valueList[index];
        }

        private bool TryGetListIndex(TKey key, out int index)
        {
            if (!_dictionary.ContainsKey(key))
            {
                index = -1;
                return false;
            }

            index = _keyList.IndexOf(key);
            return index >= 0;
        }
    }
}
