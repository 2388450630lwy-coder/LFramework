using System.Collections.Generic;
using Game.Logger;

namespace Game.Core.Internal
{
    public sealed class RedDotTrie
    {
        public const int InvalidIndex = -1;
        private const int RootIndex = 0;
        private const int DefaultCapacity = 1024;
        private const long RootPathHash = 0L;

        private readonly List<TrieNode> _nodes;
        private readonly Dictionary<long, int> _pathToIndex;
        private readonly Stack<int> _freeIndices = new();
        public int NodeCount => _nodes.Count;

        public RedDotTrie(int initialCapacity = DefaultCapacity)
        {
            _nodes = new List<TrieNode>(initialCapacity);
            _pathToIndex = new Dictionary<long, int>(initialCapacity);
            _nodes.Add(new TrieNode(InvalidIndex, RootPathHash));
            _pathToIndex[RootPathHash] = RootIndex;
        }

        public int RegisterNode(long pathHash, long parentHash)
        {
            if (_pathToIndex.TryGetValue(pathHash, out int existing))
                return existing;

            if (!_pathToIndex.TryGetValue(parentHash, out int parentIndex))
            {
                if (parentHash != RootPathHash)
                    GameLogger.LogWarning($"[RedDotTrie] RegisterNode: parentHash=0x{parentHash:X16} not registered, "
                        + $"attach pathHash=0x{pathHash:X16} to root", Channel.UI);

                parentIndex = RootIndex;
            }

            TrieNode parent = _nodes[parentIndex];
            if (parent.Children == null)
                parent.Children = new Dictionary<long, int>();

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
            return IsValidIndex(index) ? _nodes[index].ParentIndex : InvalidIndex;
        }

        public long GetPathHash(int index)
        {
            if (!IsValidIndex(index))
            {
                GameLogger.LogError($"[RedDotTrie] GetPathHash: index={index} out of range [0, {_nodes.Count})");
                return RootPathHash;
            }

            return _nodes[index].PathHash;
        }

        public int GetChildCount(int index)
        {
            if (!IsValidIndex(index))
                return 0;

            return _nodes[index].Children?.Count ?? 0;
        }

        public void GetChildren(int index, List<int> outChildren)
        {
            outChildren.Clear();
            if (!IsValidIndex(index))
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
            _nodes[index] = new TrieNode(InvalidIndex, RootPathHash);
            _freeIndices.Push(index);
            return true;
        }

        public void Clear()
        {
            _nodes.Clear();
            _pathToIndex.Clear();
            _freeIndices.Clear();
            _nodes.Add(new TrieNode(InvalidIndex, RootPathHash));
            _pathToIndex[RootPathHash] = RootIndex;
        }

        private int AllocateNode(int parentIndex, long pathHash)
        {
            TrieNode node = new TrieNode(parentIndex, pathHash);
            if (_freeIndices.Count > 0)
            {
                int freeIndex = _freeIndices.Pop();
                _nodes[freeIndex] = node;
                return freeIndex;
            }

            _nodes.Add(node);
            return _nodes.Count - 1;
        }

        private bool IsValidIndex(int index)
        {
            return index >= 0 && index < _nodes.Count;
        }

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

            public readonly bool IsRoot => ParentIndex == InvalidIndex;
            public readonly bool IsLeaf => Children == null || Children.Count == 0;
        }
    }
}
