using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UIComponents
{
    [AddComponentMenu("UIComponents/UISlider", 10)]
    public class UISlider : Slider
    {
        public void AddListener(Action<float> clickFunc)
        {
            onValueChanged?.AddListener((str) =>
            {
                clickFunc?.Invoke(str);
            });
        }

        public void RemoveListener(UnityAction<float> clickFunc)
        {
            onValueChanged?.RemoveListener(clickFunc);
        }

        public void RemoveAllListener()
        {
            onValueChanged?.RemoveAllListeners();
            onValueChanged?.Invoke(0);
        }
    }
}