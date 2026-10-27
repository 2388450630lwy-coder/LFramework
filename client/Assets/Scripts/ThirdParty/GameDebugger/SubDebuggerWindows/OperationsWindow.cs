using UnityEngine;

namespace Debugger
{
    public class OperationsWindow : DebuggerWindowBase
    {
        protected override void OnDrawScrollableWindow()
        {
            GUILayout.Label("<b>运维操作</b>");
            GUILayout.BeginVertical("box");
            {
                if (GUILayout.Button("对象池释放可回收对象", GUILayout.Height(30f)))
                {
                    //TODO:释放对象池中的可释放对象
                }

                if (GUILayout.Button("对象池释放全部未使用对象", GUILayout.Height(30f)))
                {
                    //TODO:释放对象池中的所有未使用对象
                }

                if (GUILayout.Button("卸载未使用资源", GUILayout.Height(30f)))
                {
                    //TODO:强制执行释放未被使用的资源
                }

                if (GUILayout.Button("卸载未使用资源并 GC", GUILayout.Height(30f)))
                {
                    //TODO:强制执行释放未被使用的资源,并且回收
                }

                if (GUILayout.Button("关闭游戏框架（无操作）", GUILayout.Height(30f)))
                {
                    //TODO:关闭游戏框架
                }
                if (GUILayout.Button("关闭游戏框架并重启", GUILayout.Height(30f)))
                {
                    //TODO:关闭游戏框架并重启游戏
                }
                if (GUILayout.Button("关闭游戏框架并退出", GUILayout.Height(30f)))
                {
                    //TODO:关闭游戏框架并退出游戏
                }
            }
            GUILayout.EndVertical();
        }
    }
}
