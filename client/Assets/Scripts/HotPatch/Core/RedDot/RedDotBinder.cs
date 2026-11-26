using Game.Core.Internal;
using TMPro;
using UnityEngine;

namespace Game.Core
{
    [AddComponentMenu(ComponentMenuPath)]
    public sealed class RedDotBinder : MonoBehaviour
    {
        private const string ComponentMenuPath = "Game/RedDot Binder";
        private const int DefaultMaxDisplayNumber = 99;
        private const long EmptyPathHash = 0L;

        [SerializeField]
        [RedDotPathSelector]
        [Tooltip("RedDotPaths 中的路径 hash")]
        private long _redDotPathHash;

        [SerializeField]
        [Tooltip("超过此数量显示 \"99+\"")]
        private int _maxDisplayNumber = DefaultMaxDisplayNumber;

        private GameObject _newRedDotObject;
        private GameObject _normalRedDotObject;
        private GameObject _canUpgradeRedDotObject;
        private GameObject _tipsRedDotObject;
        private GameObject _numRedDotObject;
        private TextMeshProUGUI _dotNumberText;

        private long _dynamicRootHash;
        private long[] _dynamicPathIds;

        private void Awake()
        {
            if (transform == null)
                return;

            _newRedDotObject = transform.Find("New")?.gameObject;
            _normalRedDotObject = transform.Find("Normal")?.gameObject;
            _canUpgradeRedDotObject = transform.Find("CanUpgrade")?.gameObject;
            _tipsRedDotObject = transform.Find("Tips")?.gameObject;
            _numRedDotObject = transform.Find("Num")?.gameObject;
            _dotNumberText = transform.Find("Num/NumCount")?.GetComponent<TextMeshProUGUI>();
            HideAllDots();
        }

        private void OnEnable()
        {
            AddListener();
        }

        private void OnDisable()
        {
            RemoveListener();
        }

        public void RegisterRedDotNode(long pathHash, params long[] childIds)
        {
            if (childIds == null || childIds.Length == 0)
            {
                if (_dynamicPathIds == null && pathHash == _redDotPathHash)
                    return;

                BindStaticNode(pathHash);
                return;
            }

            long parentHash = pathHash;
            for (int i = 0; i < childIds.Length - 1; i++)
                parentHash = RedDotHash.ComputeDynamic(parentHash, childIds[i]);

            BindDynamicNode(parentHash, childIds[childIds.Length - 1], pathHash, childIds);
        }

        public void UnregisterRedDotNode()
        {
            RemoveListener();
            ClearData();
            RefreshUI(RedDotState.Empty);
        }

        private void AddListener()
        {
            if (RedDotCtrl.Instance == null)
                return;

            if (_dynamicPathIds != null
                && !RedDotCtrl.Instance.TryRegisterDynamicParents(_dynamicRootHash, _dynamicPathIds, out _))
            {
                RefreshUI(RedDotState.Empty);
                return;
            }

            if (_dynamicPathIds != null)
            {   
                var dynamicParentHash = ResolveDynamicParentHash();
                RedDotCtrl.Instance.AddListener(dynamicParentHash, _dynamicPathIds[^1], OnRedDotChanged);
            }
            else
                RedDotCtrl.Instance.AddListener(_redDotPathHash, OnRedDotChanged);
        }

        private void RemoveListener()
        {
            if (RedDotCtrl.Instance == null)
                return;

            if (_dynamicPathIds != null)
            {
                var dynamicParentHash = ResolveDynamicParentHash();
                RedDotCtrl.Instance.RemoveListener(dynamicParentHash, _dynamicPathIds[^1], OnRedDotChanged);
            }
            else
                RedDotCtrl.Instance.RemoveListener(_redDotPathHash, OnRedDotChanged);
        }

        private void OnRedDotChanged(RedDotState state)
        {
            RefreshUI(state);
        }

        private void BindStaticNode(long pathHash)
        {
            RemoveListener();
            ClearData();
            _redDotPathHash = pathHash;
            AddListener();
        }

        private void BindDynamicNode(long parentHash, long childId, long rootHash, long[] childIds)
        {
            bool isSameLeaf = _dynamicPathIds != null && _dynamicPathIds[^1] == childId
                && ResolveDynamicParentHash() == parentHash;

            if (!isSameLeaf)
            {
                RemoveListener();
                _dynamicRootHash = rootHash;
                _dynamicPathIds = (long[])childIds.Clone();
            }

            AddListener();
        }

        private long ResolveDynamicParentHash()
        {
            long parentHash = _dynamicRootHash;
            for (int i = 0; i < _dynamicPathIds.Length - 1; i++)
                parentHash = RedDotHash.ComputeDynamic(parentHash, _dynamicPathIds[i]);

            return parentHash;
        }

        private void ClearData()
        {
            _redDotPathHash = EmptyPathHash;
            _dynamicRootHash = EmptyPathHash;
            _dynamicPathIds = null;
        }

        private void RefreshUI(RedDotState state)
        {
            bool isVisible = state.Visible;
            int count = state.NumberCount;
            RedDotType effectiveType = state.EffectiveType;
            for (int i = 0; i < RedDotTypeHelper.PriorityOrder.Length; i++)
            {
                RedDotType type = RedDotTypeHelper.PriorityOrder[i];
                if (type == effectiveType)
                    continue;

                GameObject otherDot = ResolveDotObject(type);
                if (otherDot != null && otherDot.activeSelf)
                    otherDot.SetActive(false);
            }

            GameObject dotObject = ResolveDotObject(effectiveType);
            if (dotObject != null && dotObject.activeSelf != isVisible)
                dotObject.SetActive(isVisible);

            if (_dotNumberText == null)
                return;

            if (isVisible && effectiveType == RedDotType.Number)
            {
                if (!_dotNumberText.gameObject.activeSelf)
                    _dotNumberText.gameObject.SetActive(true);

                string display = count > _maxDisplayNumber ? $"{_maxDisplayNumber}+" : count.ToString();
                if (_dotNumberText.text != display)
                    _dotNumberText.text = display;
            }
            else if (_dotNumberText.gameObject.activeSelf)
                _dotNumberText.gameObject.SetActive(false);
        }

        private GameObject ResolveDotObject(RedDotType type)
        {
            return type switch
            {
                RedDotType.IsNew => _newRedDotObject,
                RedDotType.Normal => _normalRedDotObject,
                RedDotType.CanUpdate => _canUpgradeRedDotObject,
                RedDotType.Tips => _tipsRedDotObject,
                RedDotType.Number => _numRedDotObject,
                _ => null,
            };
        }

        private void HideAllDots()
        {
            for (int i = 0; i < RedDotTypeHelper.PriorityOrder.Length; i++)
            {
                GameObject dotObject = ResolveDotObject(RedDotTypeHelper.PriorityOrder[i]);
                if (dotObject != null)
                    dotObject.SetActive(false);
            }
        }
    }
}
