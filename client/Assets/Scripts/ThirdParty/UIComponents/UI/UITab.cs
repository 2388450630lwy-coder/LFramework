using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;

namespace UIComponents
{
    [AddComponentMenu("UIComponents/UITab", 11)]
    public class UITab : UnityEngine.EventSystems.EventTrigger
    {
        public enum ActiveType
        {
            ActiveByScale,
            Active,
        }

        public ActiveType activeType;
        public Transform[] onTransArr;
        public Transform[] offTransArr;

        [Header("选中本 Tab 时显示的内容根节点；未选中时隐藏。")]
        public Transform contentRoot;

        private int _index;
        private Func<UITab, bool> _preCheckClickCall;
        private Action<UITab> _clickCall;

        private Func<bool> _preSelfCheckClickCall;
        private Action<UITab> _selfClickCall;
        private Action<UITab> _reclickCall;
        private Action<bool> _selectChangeCall;
        private bool _isSelected;
        private bool _isFirstSelect = true;
        private bool _isDrag;

        public int Index => _index;
        public bool IsSelected => _isSelected;

        public void Init(int index, Func<UITab, bool> preClickCall, Action<UITab> clickCall)
        {
            _index = index;
            _preCheckClickCall = preClickCall;
            _clickCall = clickCall;
        }

        public void Dispose()
        {
            _preCheckClickCall = null;
            _clickCall = null;
            _preSelfCheckClickCall = null;
            _reclickCall = null;
            _selectChangeCall = null;
            _isSelected = false;
            _isFirstSelect = true;
            _isDrag = false;
        }

        public virtual bool CanSelect()
        {
            return _preCheckClickCall?.Invoke(this) ?? true;
        }

        public override void OnPointerDown(PointerEventData eventData)
        {
            base.OnPointerDown(eventData);
            _isDrag = false;
        }

        public override void OnDrag(PointerEventData eventData)
        {
            base.OnDrag(eventData);
            _isDrag = true;
        }

        public override void OnPointerClick(PointerEventData eventData)
        {
            base.OnPointerClick(eventData);

            if (_isDrag)
                return;

            bool canSelect = _preCheckClickCall?.Invoke(this) ?? true;

            if (_isSelected)
            {
                _reclickCall?.Invoke(this);
                return;
            }

            if (!canSelect)
                return;

            if (_preSelfCheckClickCall != null && !_preSelfCheckClickCall())
                return;

            _clickCall?.Invoke(this);
            _selfClickCall?.Invoke(this);
        }

        public virtual void SetSelect(bool isSelect)
        {
            if (!_isFirstSelect && _isSelected == isSelect)
                return;

            _isFirstSelect = false;
            _isSelected = isSelect;

            if (onTransArr != null)
            {
                for (int i = 0; i < onTransArr.Length; i++)
                    SetTransActive(onTransArr[i], isSelect);
            }

            if (offTransArr != null)
            {
                for (int i = 0; i < offTransArr.Length; i++)
                    SetTransActive(offTransArr[i], !isSelect);
            }

            if (contentRoot != null)
                SetTransActive(contentRoot, isSelect);

            _selectChangeCall?.Invoke(isSelect);
        }

        private void SetTransActive(Transform trans, bool active)
        {
            if (trans == null)
                return;

            if (activeType == ActiveType.Active)
                trans.gameObject.SetActive(active);
            else
                trans.localScale = active ? Vector3.one : Vector3.zero;
        }

        public void AddPreCheckClickListener(Func<bool> action)
        {
            if (action != null)
            {
                _preSelfCheckClickCall -= action;
                _preSelfCheckClickCall += action;
            }
        }

        public void RemovePreCheckClickListener(Func<bool> action)
        {
            if (action != null)
                _preSelfCheckClickCall -= action;
        }

        public void AddSelectChangeListener(Action<bool> action)
        {
            if (action != null)
            {
                _selectChangeCall -= action;
                _selectChangeCall += action;
            }
        }

        public void RemoveSelectChangeListener(Action<bool> action)
        {
            if (action != null)
                _selectChangeCall -= action;
        }

        public void AddReclickListener(Action<UITab> action)
        {
            if (action != null)
            {
                _reclickCall -= action;
                _reclickCall += action;
            }
        }

        public void RemoveReclickListener(Action<UITab> action)
        {
            if (action != null)
                _reclickCall -= action;
        }

        public void AddClickListener(Action<UITab> clickCall)
        {
            if (clickCall != null)
            {
                _selfClickCall -= clickCall;
                _selfClickCall += clickCall;
            }
        }

        public void RemoveClickListener(Action<UITab> clickCall)
        {
            if (clickCall != null)
                _selfClickCall -= clickCall;
        }
    }
}