using TMPro;
using UnityEngine;

namespace Game.Core
{
    [AddComponentMenu(ComponentMenuPath)]
    public sealed class RedDotBinder : MonoBehaviour
    {
        private const string ComponentMenuPath = "Game/RedDot Binder";
        private const int DefaultMaxDisplayNumber = 99;
        private const int UnsetCount = -1;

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

        private bool _isLastVisible;
        private int _lastCount = UnsetCount;
        private RedDotType _lastType;
        private bool _isBound;

        private bool _isDynamic;
        private long _dynamicParentHash;
        private long _dynamicChildId;

        private void Awake()
        {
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
            BindListener();
        }

        private void OnDisable()
        {
            UnbindListener();
        }

        [ContextMenu("Force Refresh")]
        public void ForceRefresh()
        {
            if (RedDotCtrl.Instance == null)
                return;

            _lastCount = UnsetCount;
            RedDotState state = RedDotCtrl.Instance.GetState(_isDynamic ? _dynamicParentHash : _redDotPathHash);

            ApplyState(state);
        }

        public void SetPathHash(long pathHash)
        {
            if (!_isDynamic && pathHash == _redDotPathHash)
                return;

            RebindStatic(pathHash);
        }

        internal void ApplyDynamicNode(long parentHash, long childId)
        {
            if (_isDynamic && _dynamicParentHash == parentHash && _dynamicChildId == childId)
                return;

            UnbindListener();
            _isDynamic = true;
            _dynamicParentHash = parentHash;
            _dynamicChildId = childId;
            if (isActiveAndEnabled)
                BindListener();
        }

        /// <summary>清除动态节点，并恢复 Inspector 配置的静态路径。</summary>
        internal void ResetDynamicNode()
        {
            UnbindListener();
            _isDynamic = false;
            _dynamicParentHash = 0L;
            _dynamicChildId = 0L;
            ApplyState(RedDotState.Empty);
            if (isActiveAndEnabled)
                BindListener();
        }

        private void RebindStatic(long pathHash)
        {
            UnbindListener();
            _isDynamic = false;
            _redDotPathHash = pathHash;
            _dynamicParentHash = 0L;
            _dynamicChildId = 0L;
            if (isActiveAndEnabled)
                BindListener();
        }

        private void BindListener()
        {
            if (_isBound)
                return;

            _isBound = RedDotCtrl.Instance.AddListener(_isDynamic ? _dynamicParentHash : _redDotPathHash, OnRedDotChanged);
        }

        private void UnbindListener()
        {
            if (!_isBound)
                return;

            _isBound = false;
            RedDotCtrl.Instance.RemoveListener(_isDynamic ? _dynamicParentHash : _redDotPathHash, OnRedDotChanged);
        }

        private void OnRedDotChanged(RedDotState state)
        {
            ApplyState(state);
        }

        private void ApplyState(RedDotState state)
        {
            bool isVisible = state.Visible;
            int count = state.NumberCount;
            RedDotType effectiveType = state.EffectiveType;
            if (isVisible == _isLastVisible && count == _lastCount && effectiveType == _lastType)
                return;

            if (effectiveType != _lastType)
            {
                GameObject previousDot = ResolveDotObject(_lastType);
                if (previousDot != null && previousDot.activeSelf)
                    previousDot.SetActive(false);
            }

            _isLastVisible = isVisible;
            _lastCount = count;
            _lastType = effectiveType;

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
            {
                _dotNumberText.gameObject.SetActive(false);
            }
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
