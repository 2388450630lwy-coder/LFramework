using TMPro;
using UnityEngine;

namespace Game.Core
{
    [AddComponentMenu("Game/RedDot Binder")]
    public sealed class RedDotBinder : MonoBehaviour
    {
        private const int DefaultMaxDisplayNumber = 99;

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
        private int _lastCount = -1;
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

            _lastCount = -1;

            RedDotState state = _isDynamic ? RedDotCtrl.Instance.GetState(_dynamicParentHash, _dynamicChildId)
                : RedDotCtrl.Instance.GetState(_redDotPathHash);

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
            _dynamicParentHash = 0;
            _dynamicChildId = 0;
            ApplyState(RedDotState.Empty);

            if (isActiveAndEnabled)
                BindListener();
        }

        private void RebindStatic(long pathHash)
        {
            UnbindListener();
            _isDynamic = false;
            _redDotPathHash = pathHash;
            _dynamicParentHash = 0;
            _dynamicChildId = 0;

            if (isActiveAndEnabled)
                BindListener();
        }

        private void OnRedDotChanged(RedDotState state)
        {
            ApplyState(state);
        }

        private void ApplyState(RedDotState state)
        {
            bool visible = state.Visible;
            int count = state.NumberCount;
            RedDotType effectiveType = state.EffectiveType;

            if (visible == _isLastVisible && count == _lastCount && effectiveType == _lastType)
                return;

            if (effectiveType != _lastType)
            {
                GameObject previousDot = ResolveDotObject(_lastType);
                if (previousDot != null && previousDot.activeSelf)
                    previousDot.SetActive(false);
            }

            _isLastVisible = visible;
            _lastCount = count;
            _lastType = effectiveType;

            GameObject dotObject = ResolveDotObject(effectiveType);
            if (dotObject != null && dotObject.activeSelf != visible)
                dotObject.SetActive(visible);

            if (_dotNumberText == null)
                return;

            if (visible && effectiveType == RedDotType.Number)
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

        private void BindListener()
        {
            if (_isBound)
                return;

            RedDotCtrl ctrl = RedDotCtrl.Instance;
            if (ctrl == null)
                return;

            _isBound = _isDynamic ? ctrl.AddListener(_dynamicParentHash, _dynamicChildId, OnRedDotChanged)
                : ctrl.AddListener(_redDotPathHash, OnRedDotChanged);
        }

        private void UnbindListener()
        {
            if (!_isBound)
                return;

            _isBound = false;
            RedDotCtrl ctrl = RedDotCtrl.Instance;
            if (ctrl == null)
                return;

            if (_isDynamic)
                ctrl.RemoveListener(_dynamicParentHash, _dynamicChildId, OnRedDotChanged);
            else
                ctrl.RemoveListener(_redDotPathHash, OnRedDotChanged);
        }
    }
}
