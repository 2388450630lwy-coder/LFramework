using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace Game.Core
{
    public enum FsmGraphConditionKind
    {
        None = 0,
        BlackboardBool = 1,
        OwnerBool = 2
    }

    public enum FsmGraphOwnerFieldKind
    {
        Bool = 0,
        Int = 1,
        Float = 2,
        String = 3
    }

    public enum FsmGraphConditionOp
    {
        IsTrue = 0,
        IsFalse = 1,
        Equal = 2,
        NotEqual = 3,
        Greater = 4,
        GreaterOrEqual = 5,
        Less = 6,
        LessOrEqual = 7
    }

    [Serializable]
    public sealed class FsmGraphOwnerFieldData
    {
        [SerializeField]
        private string _name;

        [SerializeField]
        private FsmGraphOwnerFieldKind _kind = FsmGraphOwnerFieldKind.Bool;

        public string Name
        {
            get => _name;
            set => _name = value;
        }

        public FsmGraphOwnerFieldKind Kind
        {
            get => _kind;
            set => _kind = value;
        }
    }

    [Serializable]
    public sealed class FsmGraphNodeData
    {
        [SerializeField]
        [FormerlySerializedAs("Id")]
        private string _id;

        [SerializeField]
        [FormerlySerializedAs("StateTypeName")]
        private string _stateTypeName;

        [SerializeField]
        private string _className;

        [SerializeField]
        private string _generatedClassName;

        [SerializeField]
        [FormerlySerializedAs("IsComposite")]
        private bool _isComposite;

        [SerializeField]
        [FormerlySerializedAs("DefaultChildNodeId")]
        private string _defaultChildNodeId;

        [SerializeField]
        [FormerlySerializedAs("ChildNodeIds")]
        private string[] _childNodeIds = Array.Empty<string>();

        [SerializeField]
        [FormerlySerializedAs("Position")]
        private Vector2 _position;

        public string Id
        {
            get => _id;
            set => _id = value;
        }

        public string StateTypeName
        {
            get => _stateTypeName;
            set => _stateTypeName = value;
        }

        public string ClassName
        {
            get => _className;
            set => _className = value;
        }

        public string GeneratedClassName
        {
            get => _generatedClassName;
            set => _generatedClassName = value;
        }

        public bool IsComposite
        {
            get => _isComposite;
            set => _isComposite = value;
        }

        public string DefaultChildNodeId
        {
            get => _defaultChildNodeId;
            set => _defaultChildNodeId = value;
        }

        public string[] ChildNodeIds
        {
            get => _childNodeIds ?? Array.Empty<string>();
            set => _childNodeIds = value ?? Array.Empty<string>();
        }

        public Vector2 Position
        {
            get => _position;
            set => _position = value;
        }
    }

    [Serializable]
    public sealed class FsmGraphEdgeData
    {
        [SerializeField]
        [FormerlySerializedAs("FromNodeId")]
        private string _fromNodeId;

        [SerializeField]
        [FormerlySerializedAs("ToNodeId")]
        private string _toNodeId;

        [SerializeField]
        [FormerlySerializedAs("ParentCompositeNodeId")]
        private string _parentCompositeNodeId;

        [SerializeField]
        [FormerlySerializedAs("ConditionKind")]
        private FsmGraphConditionKind _conditionKind = FsmGraphConditionKind.None;

        [SerializeField]
        [FormerlySerializedAs("ConditionKey")]
        private string _conditionKey;

        [SerializeField]
        private FsmGraphOwnerFieldKind _conditionValueKind = FsmGraphOwnerFieldKind.Bool;

        [SerializeField]
        private FsmGraphConditionOp _conditionOp = FsmGraphConditionOp.IsTrue;

        [SerializeField]
        private string _conditionCompareValue;

        public string FromNodeId
        {
            get => _fromNodeId;
            set => _fromNodeId = value;
        }

        public string ToNodeId
        {
            get => _toNodeId;
            set => _toNodeId = value;
        }

        public string ParentCompositeNodeId
        {
            get => _parentCompositeNodeId;
            set => _parentCompositeNodeId = value;
        }

        public FsmGraphConditionKind ConditionKind
        {
            get => _conditionKind;
            set => _conditionKind = value;
        }

        public string ConditionKey
        {
            get => _conditionKey;
            set => _conditionKey = value;
        }

        public FsmGraphOwnerFieldKind ConditionValueKind
        {
            get => _conditionValueKind;
            set => _conditionValueKind = value;
        }

        public FsmGraphConditionOp ConditionOp
        {
            get => _conditionOp;
            set => _conditionOp = value;
        }

        public string ConditionCompareValue
        {
            get => _conditionCompareValue;
            set => _conditionCompareValue = value;
        }
    }
}
