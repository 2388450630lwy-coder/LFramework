using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Game.Core
{
    [CreateAssetMenu(fileName = "FsmGraph", menuName = "游戏框架/状态机/状态图", order = 20)]
    public sealed class FsmGraphAsset : ScriptableObject
    {
        [SerializeField]
        [FormerlySerializedAs("OwnerTypeName")]
        private string _ownerTypeName;

        [SerializeField]
        private string _ownerClassName;

        [SerializeField]
        private string _generatedNamespace;

        [SerializeField]
        [FormerlySerializedAs("RootNodeId")]
        private string _rootNodeId;

        [SerializeField]
        [FormerlySerializedAs("Nodes")]
        private List<FsmGraphNodeData> _nodes = new();

        [SerializeField]
        [FormerlySerializedAs("Edges")]
        private List<FsmGraphEdgeData> _edges = new();

        [SerializeField]
        private List<FsmGraphOwnerFieldData> _ownerFields = new();

        [SerializeField]
        private string _lastGeneratedSignature;

        [SerializeField]
        private string _generatedOwnerClassName;

        [SerializeField]
        private List<string> _generatedUserClassNames = new();

        public string OwnerTypeName
        {
            get => _ownerTypeName;
            set => _ownerTypeName = value;
        }

        public string OwnerClassName
        {
            get => _ownerClassName;
            set => _ownerClassName = value;
        }

        public string GeneratedNamespace
        {
            get => _generatedNamespace;
            set => _generatedNamespace = value;
        }

        public string RootNodeId
        {
            get => _rootNodeId;
            set => _rootNodeId = value;
        }

        public List<FsmGraphNodeData> Nodes
        {
            get
            {
                if (_nodes == null)
                    _nodes = new List<FsmGraphNodeData>();

                return _nodes;
            }
            set => _nodes = value ?? new List<FsmGraphNodeData>();
        }

        public List<FsmGraphEdgeData> Edges
        {
            get
            {
                if (_edges == null)
                    _edges = new List<FsmGraphEdgeData>();

                return _edges;
            }
            set => _edges = value ?? new List<FsmGraphEdgeData>();
        }

        public List<FsmGraphOwnerFieldData> OwnerFields
        {
            get
            {
                if (_ownerFields == null)
                    _ownerFields = new List<FsmGraphOwnerFieldData>();

                return _ownerFields;
            }
            set => _ownerFields = value ?? new List<FsmGraphOwnerFieldData>();
        }

        public string LastGeneratedSignature
        {
            get => _lastGeneratedSignature;
            set => _lastGeneratedSignature = value;
        }

        public string GeneratedOwnerClassName
        {
            get => _generatedOwnerClassName;
            set => _generatedOwnerClassName = value;
        }

        public List<string> GeneratedUserClassNames
        {
            get
            {
                if (_generatedUserClassNames == null)
                    _generatedUserClassNames = new List<string>();

                return _generatedUserClassNames;
            }
            set => _generatedUserClassNames = value ?? new List<string>();
        }

        public bool TryGetNode(string nodeId, out FsmGraphNodeData node)
        {
            node = null;
            if (string.IsNullOrEmpty(nodeId) || Nodes == null)
                return false;

            for (int i = 0; i < Nodes.Count; i++)
            {
                FsmGraphNodeData candidate = Nodes[i];
                if (candidate == null || candidate.Id != nodeId)
                    continue;

                node = candidate;
                return true;
            }

            return false;
        }

        public FsmGraphNodeData FindNode(string nodeId)
        {
            TryGetNode(nodeId, out FsmGraphNodeData node);
            return node;
        }

        public bool TryGetOwnerField(string name, out FsmGraphOwnerFieldData field)
        {
            field = null;
            if (string.IsNullOrEmpty(name) || OwnerFields == null)
                return false;

            for (int i = 0; i < OwnerFields.Count; i++)
            {
                FsmGraphOwnerFieldData candidate = OwnerFields[i];
                if (candidate == null || candidate.Name != name)
                    continue;

                field = candidate;
                return true;
            }

            return false;
        }

        public FsmGraphOwnerFieldData FindOwnerField(string name)
        {
            TryGetOwnerField(name, out FsmGraphOwnerFieldData field);
            return field;
        }
    }
}
