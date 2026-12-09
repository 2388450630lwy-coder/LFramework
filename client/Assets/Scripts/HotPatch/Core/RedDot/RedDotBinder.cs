using TMPro;
using UnityEngine;

namespace Game.Core
{
    [AddComponentMenu(ComponentMenuPath)]
    public sealed class RedDotBinder : MonoBehaviour
    {
        private const string ComponentMenuPath = "Game/RedDot Binder";
        private const int DefaultMaxDisplayNumber = 99;

        [SerializeField]
        [RedDotPathSelector]
        [Tooltip("RedDotPaths 中的路径")]
        private string _redDotPath;

        [SerializeField]
        [Tooltip("超过此数量显示 \"99+\"")]
        private int _maxDisplayNumber = DefaultMaxDisplayNumber;

        private GameObject _newRedDotObject;
        private GameObject _normalRedDotObject;
        private GameObject _canUpgradeRedDotObject;
        private GameObject _tipsRedDotObject;
        private GameObject _numRedDotObject;
        private TextMeshProUGUI _dotNumberText;

        private string _dynamicRootPath;
        private RedDotSegment[] _dynamicChildren;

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

        public void RegisterRedDotNode(string path)
        {
            if (_dynamicChildren == null && path == _redDotPath)
                return;

            BindStaticNode(path);
        }

        public void RegisterRedDotNode(string path, params RedDotSegment[] childIds)
        {
            if (childIds == null || childIds.Length == 0)
            {
                RegisterRedDotNode(path);
                return;
            }

            if (IsSameChildren(path, childIds))
                return;

            RemoveListener();
            _dynamicRootPath = path;
            _dynamicChildren = childIds;
            AddListener();
        }

        public void UnregisterRedDotNode()
        {
            RemoveListener();
            ClearData();
            RefreshUI(RedDotState.Empty);
        }

        private void AddListener()
        {
            if (!isActiveAndEnabled || RedDotCtrl.Instance == null)
                return;

            if (_dynamicChildren != null)
            {
                if (!RedDotCtrl.Instance.AddListener(_dynamicRootPath, OnRedDotChanged, _dynamicChildren))
                    RefreshUI(RedDotState.Empty);
                return;
            }

            RedDotCtrl.Instance.AddListener(_redDotPath, OnRedDotChanged);
        }

        private void RemoveListener()
        {
            if (RedDotCtrl.Instance == null)
                return;

            if (_dynamicChildren != null)
                RedDotCtrl.Instance.RemoveListener(_dynamicRootPath, OnRedDotChanged, _dynamicChildren);
            else
                RedDotCtrl.Instance.RemoveListener(_redDotPath, OnRedDotChanged);
        }

        private void OnRedDotChanged(RedDotState state)
        {
            RefreshUI(state);
        }

        private void BindStaticNode(string path)
        {
            RemoveListener();
            ClearData();
            _redDotPath = path;
            AddListener();
        }

        private bool IsSameChildren(string path, RedDotSegment[] childIds)
        {
            if (_dynamicChildren == null || _dynamicRootPath != path || _dynamicChildren.Length != childIds.Length)
                return false;

            for (int i = 0; i < childIds.Length; i++)
            {
                if (!_dynamicChildren[i].Equals(childIds[i]))
                    return false;
            }

            return true;
        }

        private void ClearData()
        {
            // _redDotPath 不用清理，需要保存编辑器设置的路径
            _dynamicRootPath = null;
            _dynamicChildren = null;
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
