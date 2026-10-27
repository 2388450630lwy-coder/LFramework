using UnityEngine;
using Game.Logger;

namespace Debugger
{
    public class GameSettingWindow : GMSubWindowBase
    {
        public override void Show()
        {
            if (GUILayout.Button("Test"))
            {
                GameLogger.Log("hhh");
            }
        }
    }
}