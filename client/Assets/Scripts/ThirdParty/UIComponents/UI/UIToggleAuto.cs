using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using System;

namespace UIComponents
{
    [AddComponentMenu("UIComponents/UIToggleAuto", 10)]
    public class UIToggleAuto : Toggle
    {

        public Transform off;

        public void AddListener(Action<bool> clickFunc)
        {
            onValueChanged?.AddListener((isOn) =>
            {
                off.gameObject.SetActive(!isOn);
                clickFunc?.Invoke(isOn);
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
