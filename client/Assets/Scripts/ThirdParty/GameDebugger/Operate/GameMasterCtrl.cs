using System.Collections.Generic;
using Game.Core;
using Game.Core.UI.Module;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Debugger
{
    /// <summary>
    /// 游戏 GM 操作控制器（开发构建快捷键）。
    /// </summary>
    public class GameMasterCtrl
    {
        public void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
                return;

            UIManager.Instance.Navigate(UIModuleName.ITEM_DETAIL_MODULE, 1001);
#endif
        }

        public void OnDispose()
        {
        }
    }
}