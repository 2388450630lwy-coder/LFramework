using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UIComponents
{
    [AddComponentMenu("UIComponents/UIDropDown", 10)]
    public class UIDropDown : Dropdown
    {
        private Action _clickCallback;
        public void AddListener(Action<int> clickFunc)
        {
            onValueChanged.AddListener((index) =>
            {
                clickFunc?.Invoke(index);
            });
        }

        public override void OnPointerClick(PointerEventData eventData)
        {
            base.OnPointerClick(eventData);
            _clickCallback?.Invoke();
        }

        public void SetClickCallback(Action clickCallback)
        {
            _clickCallback = clickCallback;
        }

        public void RemoveListener(UnityAction<int> clickFunc)
        {
            onValueChanged?.RemoveListener(clickFunc);
        }

        public void RemoveAllListener()
        {
            onValueChanged?.RemoveAllListeners();
            //onValueChanged?.Invoke(0);
            _clickCallback = null;
        }
    }
}