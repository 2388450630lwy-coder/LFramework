using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace UIComponents
{
    [AddComponentMenu("UIComponents/UITmpDropDown", 10)]
    public class UITmpDropDown : TMP_Dropdown
    {
        // 下拉菜单显示时
        public UnityEvent OnDropdownShow;

        // 下拉菜单收起时
        public UnityEvent OnDropdownCancel;


        protected override GameObject CreateDropdownList(GameObject template)
        {
            GameObject result = base.CreateDropdownList(template);

            OnDropdownShow?.Invoke();

            return result;
        }

        protected override void DestroyDropdownList(GameObject dropdownList)
        {
            base.DestroyDropdownList(dropdownList);

            OnDropdownCancel?.Invoke();
        }

        // --------------------------------------- 添加事件 ----------------------------------------------
        public void AddListener_DropShow(Action _dropShowAction)
        {
            OnDropdownShow.AddListener(() =>
            {
                _dropShowAction?.Invoke();
            });
        }

        public void AddListener_DropCancel(Action _dropCancelAction)
        {
            OnDropdownCancel.AddListener(() =>
            {
                _dropCancelAction?.Invoke();
            });
        }

        // 选项变动时的回调
        public void AddListener(Action<int> clickFunc)
        {
            onValueChanged.AddListener((index) =>
            {
                clickFunc?.Invoke(index);
            });
        }


        //--------------------------------------- 移除事件 ----------------------------------------------

        public void RemoveListener(UnityAction<int> clickFunc)
        {
            onValueChanged?.RemoveListener(clickFunc);
        }

        public void RemoveAllListener()
        {
            OnDropdownShow?.RemoveAllListeners();
            OnDropdownShow?.Invoke();
            OnDropdownCancel?.RemoveAllListeners();
            OnDropdownCancel?.Invoke();
            onValueChanged?.RemoveAllListeners();
            onValueChanged?.Invoke(0);
        }
    }
}