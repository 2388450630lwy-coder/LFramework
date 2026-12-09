using System.Collections.Generic;
using Game.Logger;

namespace Game.Core.Internal
{
    public sealed class RedDotTrie
    {
        public const int InvalidIndex = -1;
        private const int RootIndex = 0;
        private const int DefaultCapacity = 1024;

        private readonly List<TrieNode> _nodes;
        private readonly Dictionary<string, int> _staticPathToIndex;
        private readonly Stack<int> _freeIndices = new();
        public int NodeCount => _nodes.Count;

        public RedDotTrie(int initialCapacity = DefaultCapacity)
        {
            _nodes = new List<TrieNode>(initialCapacity);
            _staticPathToIndex = new Dictionary<string, int>(initialCapacity);
            _nodes.Add(new TrieNode(InvalidIndex, default, false));
        }

        public int RegisterStatic(string path, string parentPath)
        {
            if (string.IsNullOrEmpty(path))
                return RootIndex;

            if (_staticPathToIndex.TryGetValue(path, out int existing))
                return existing;

            int parentIndex = RootIndex;
            if (!string.IsNullOrEmpty(parentPath) && !_staticPathToIndex.TryGetValue(parentPath, out parentIndex))
            {
                GameLogger.LogWarning($"[RedDotTrie] RegisterStatic: parent={parentPath} not registered, "
                    + $"attach path={path} to root", Channel.UI);
                parentIndex = RootIndex;
            }

            RedDotSegment segment = new RedDotSegment(path);
            int index = AllocateNode(parentIndex, segment, true);
            AddChild(parentIndex, segment, index);
            _staticPathToIndex[path] = index;
            return index;
        }

        public bool TryGetStatic(string path, out int index)
        {
            if (string.IsNullOrEmpty(path))
            {
                index = InvalidIndex;
                return false;
            }

            return _staticPathToIndex.TryGetValue(path, out index);
        }

        public int GetOrAddDynamic(int parentIndex, RedDotSegment segment)
        {
            if (TryGetChild(parentIndex, segment, out int existing))
                return existing;

            int index = AllocateNode(parentIndex, segment, false);
            AddChild(parentIndex, segment, index);
            return index;
        }

        public bool TryGetChild(int parentIndex, RedDotSegment segment, out int childIndex)
        {
            childIndex = InvalidIndex;
            if (!IsValidIndex(parentIndex))
                return false;

            Dictionary<RedDotSegment, int> children = _nodes[parentIndex].Children;
            if (children == null)
                return false;

            return children.TryGetValue(segment, out childIndex);
        }

        public int GetParentIndex(int index)
        {
            return IsValidIndex(index) ? _nodes[index].ParentIndex : InvalidIndex;
        }

        public bool IsStatic(int index)
        {
            return IsValidIndex(index) && _nodes[index].IsStatic;
        }

        public bool IsActiveNode(int index)
        {
            return IsValidIndex(index) && _nodes[index].ParentIndex != InvalidIndex;
        }

        public RedDotSegment GetSegment(int index)
        {
            return IsValidIndex(index) ? _nodes[index].Segment : default;
        }

        public string GetStaticPath(int index)
        {
            if (!IsStatic(index))
                return null;

            return _nodes[index].Segment.Text;
        }

        public void GetChildren(int index, List<int> outChildren)
        {
            outChildren.Clear();
            if (!IsValidIndex(index))
                return;

            Dictionary<RedDotSegment, int> children = _nodes[index].Children;
            if (children == null)
                return;

            foreach (KeyValuePair<RedDotSegment, int> pair in children)
                outChildren.Add(pair.Value);
        }

        public bool TryRemoveDynamic(int index)
        {
            if (!IsActiveNode(index) || _nodes[index].IsStatic || GetChildCount(index) != 0)
                return false;

            TrieNode node = _nodes[index];
            int parentIndex = node.ParentIndex;
            if (parentIndex != InvalidIndex)
            {
                TrieNode parent = _nodes[parentIndex];
                if (parent.Children != null)
                {
                    parent.Children.Remove(node.Segment);
                    if (parent.Children.Count == 0)
                        parent.Children = null;
                    _nodes[parentIndex] = parent;
                }
            }

            _nodes[index] = new TrieNode(InvalidIndex, default, false);
            _freeIndices.Push(index);
            return true;
        }

        public void Clear()
        {
            _nodes.Clear();
            _staticPathToIndex.Clear();
            _freeIndices.Clear();
            _nodes.Add(new TrieNode(InvalidIndex, default, false));
        }

        private int GetChildCount(int index)
        {
            if (!IsValidIndex(index))
                return 0;

            return _nodes[index].Children?.Count ?? 0;
        }

        private void AddChild(int parentIndex, RedDotSegment segment, int childIndex)
        {
            TrieNode parent = _nodes[parentIndex];
            parent.Children ??= new Dictionary<RedDotSegment, int>();
            parent.Children[segment] = childIndex;
            _nodes[parentIndex] = parent;
        }

        private int AllocateNode(int parentIndex, RedDotSegment segment, bool isStatic)
        {
            TrieNode node = new TrieNode(parentIndex, segment, isStatic);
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
            public RedDotSegment Segment;
            public bool IsStatic;
            public Dictionary<RedDotSegment, int> Children;

            public TrieNode(int parentIndex, RedDotSegment segment, bool isStatic)
            {
                ParentIndex = parentIndex;
                Segment = segment;
                IsStatic = isStatic;
                Children = null;
            }
        }
    }
}
