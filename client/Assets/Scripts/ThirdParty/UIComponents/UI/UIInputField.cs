using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UIComponents
{
    [AddComponentMenu("UIComponents/UIInputField", 10)]
    public class UIInputField : InputField
    {
        private Action onSelect;
        public void AddListener(Action<string> clickFunc)
        {
            onValueChanged.AddListener((str) =>
            {
                clickFunc?.Invoke(str);
            });
        }

        public void RemoveListener(UnityAction<string> clickFunc)
        {
            onValueChanged?.RemoveListener(clickFunc);
        }

        public void RemoveAllListener()
        {
            onValueChanged?.RemoveAllListeners();
            onValueChanged?.Invoke("");
        }

        public void SetOnSelect(Action onSelect)
        {
            this.onSelect = onSelect;
        }
        
        public override void OnSelect(BaseEventData eventData)
        {
            base.OnSelect(eventData);
            onSelect?.Invoke();
        }
    }
}