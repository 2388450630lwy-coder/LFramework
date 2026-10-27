using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UIComponents
{
    [AddComponentMenu("UIComponents/UIToggle", 10)]
    public class UIToggle : Toggle
    {
        private object _label;

        public object Label
        {
            get
            {
                return _label;
            }
            set
            {
                _label = value;
            }
        }

        public void AddListener(Action<bool> clickFunc)
        {
            onValueChanged?.AddListener((isOn) =>
            {
                clickFunc?.Invoke(isOn);
            });
        }

        public void AddListener(Action<bool, object> clickFunc)
        {
            onValueChanged?.AddListener((isOn) =>
            {
                clickFunc?.Invoke(isOn, _label);
            });
        }

        public void RemoveListener(UnityAction<bool> clickFunc)
        {
            onValueChanged?.RemoveListener(clickFunc);
        }

        public void RemoveAllListener()
        {
            onValueChanged?.RemoveAllListeners();
            onValueChanged?.Invoke(false);
        }
    }
}