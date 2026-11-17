using System.Collections.Generic;
using Game.Core;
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

            LocalizationManager manager = LocalizationManager.Instance;
            if (manager == null || !manager.IsReady)
                return;

            IReadOnlyList<GameLanguage> languages = manager.SupportedLanguages;
            if (languages == null || languages.Count == 0)
                return;

            GameLanguage current = manager.CurrentLanguage;
            int index = 0;
            for (int i = 0; i < languages.Count; i++)
            {
                if (languages[i] == current)
                {
                    index = (i + 1) % languages.Count;
                    break;
                }
            }

            manager.SetLanguage(languages[index]);
#endif
        }

        public void OnDispose()
        {
        }
    }
}