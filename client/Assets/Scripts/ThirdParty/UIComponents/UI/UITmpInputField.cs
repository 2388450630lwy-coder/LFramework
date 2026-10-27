using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using UnityEngine.Events;

namespace UIComponents
{
    [AddComponentMenu("UIComponents/UITmpInputField", 10)]
    public class UITmpInputField : TMP_InputField
    {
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
    }
}