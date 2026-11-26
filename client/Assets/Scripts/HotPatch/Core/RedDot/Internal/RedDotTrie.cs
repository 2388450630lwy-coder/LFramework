using System.Collections.Generic;
using Game.Logger;

namespace Game.Core.Internal
{
    /// <summary>路径 hash → 节点索引，运行时无字符串分配。</summary>
    public class RedDotTrie
    {
        private struct TrieNode
        {
            public int ParentIndex;
            public long PathHash;
            public Dictionary<long, int> Children;

            public TrieNode(int parentIndex, long pathHash)
            {
                ParentIndex = parentIndex;
                PathHash = pathHash;
                Children = null;
            }

            public bool IsRoot => ParentIndex == InvalidIndex;
            public bool IsLeaf => Children == null || Children.Count == 0;
        }

        public const int RootIndex = 0;
        public const int InvalidIndex = -1;
        private const int DefaultCapacity = 1024;

        private readonly List<TrieNode> _nodes;
        private readonly Dictionary<long, int> _pathToIndex;
        private readonly Stack<int> _freeIndices = new();

        /// <summary>含已删除的空位（PathHash 为 0），遍历时需跳过。</summary>
        public int NodeCount => _nodes.Count;

        public RedDotTrie(int initialCapacity = DefaultCapacity)
        {
            _nodes = new List<TrieNode>(initialCapacity);
            _pathToIndex = new Dictionary<long, int>(initialCapacity);
            _nodes.Add(new TrieNode(InvalidIndex, 0L));
            _pathToIndex[0L] = RootIndex;
        }

        public int RegisterNode(long pathHash, long parentHash)
        {
            if (_pathToIndex.TryGetValue(pathHash, out int existing))
                return existing;

            if (!_pathToIndex.TryGetValue(parentHash, out int parentIndex))
            {
                if (parentHash != 0L)
                    GameLogger.LogWarning($"[RedDotTrie] RegisterNode: parentHash=0x{parentHash:X16} not registered, "
                        + $"attach pathHash=0x{pathHash:X16} to root", Channel.UI);

                parentIndex = RootIndex;
            }

            TrieNode parent = _nodes[parentIndex];
            if (parent.Children == null)
            {
                parent.Children = new Dictionary<long, int>();
                _nodes[parentIndex] = parent;
            }

            int newIndex = AllocateNode(parentIndex, pathHash);
            parent.Children[pathHash] = newIndex;
            _nodes[parentIndex] = parent;
            _pathToIndex[pathHash] = newIndex;
            return newIndex;
        }

        public int FindIndex(long pathHash)
        {
            return _pathToIndex.TryGetValue(pathHash, out int index) ? index : InvalidIndex;
        }

        public int GetParentIndex(int index)
        {
            return index >= 0 && index < _nodes.Count ? _nodes[index].ParentIndex : InvalidIndex;
        }

        public long GetPathHash(int index)
        {
            if (index < 0 || index >= _nodes.Count)
            {
                GameLogger.LogError($"[RedDotTrie] GetPathHash: index={index} out of range [0, {_nodes.Count})");
                return 0L;
            }

            return _nodes[index].PathHash;
        }

        public int GetChildCount(int index)
        {
            if (index < 0 || index >= _nodes.Count)
                return 0;

            return _nodes[index].Children?.Count ?? 0;
        }

        public void GetChildren(int index, List<int> outChildren)
        {
            outChildren.Clear();

            if (index < 0 || index >= _nodes.Count)
                return;

            Dictionary<long, int> children = _nodes[index].Children;
            if (children == null)
                return;

            foreach (KeyValuePair<long, int> pair in children)
                outChildren.Add(pair.Value);
        }

        public bool TryRemoveNode(long pathHash)
        {
            if (!_pathToIndex.TryGetValue(pathHash, out int index))
                return false;

            TrieNode node = _nodes[index];
            if (!node.IsLeaf || node.IsRoot)
                return false;

            int parentIndex = node.ParentIndex;
            if (parentIndex != InvalidIndex)
            {
                TrieNode parent = _nodes[parentIndex];
                parent.Children?.Remove(node.PathHash);
                _nodes[parentIndex] = parent;
            }

            _pathToIndex.Remove(pathHash);
            _nodes[index] = new TrieNode(InvalidIndex, 0L);
            _freeIndices.Push(index);
            return true;
        }

        public void Clear()
        {
            _nodes.Clear();
            _pathToIndex.Clear();
            _freeIndices.Clear();
            _nodes.Add(new TrieNode(InvalidIndex, 0L));
            _pathToIndex[0L] = RootIndex;
        }

        private int AllocateNode(int parentIndex, long pathHash)
        {
            var node = new TrieNode(parentIndex, pathHash);
            if (_freeIndices.Count > 0)
            {
                int freeIndex = _freeIndices.Pop();
                _nodes[freeIndex] = node;
                return freeIndex;
            }

            _nodes.Add(node);
            return _nodes.Count - 1;
        }
    }
}
