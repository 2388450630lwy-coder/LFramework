using System;
using UnityEngine;

namespace Debugger
{
    public class PathInformationWindow : DebuggerWindowBase
    {
        protected override void OnDrawScrollableWindow()
        {
            GUILayout.Label("<b>Path Information</b>");
            GUILayout.BeginVertical("box");
            {
                DrawItem("Current Directory", GetRegularPath(Environment.CurrentDirectory));
                DrawItem("Data Path", GetRegularPath(Application.dataPath));
                DrawItem("Persistent Data Path", GetRegularPath(Application.persistentDataPath));
                DrawItem("Streaming Assets Path", GetRegularPath(Application.streamingAssetsPath));
                DrawItem("Temporary Cache Path", GetRegularPath(Application.temporaryCachePath));
#if UNITY_2018_3_OR_NEWER
                DrawItem("Console Log Path", GetRegularPath(Application.consoleLogPath));
#endif
            }
            GUILayout.EndVertical();
        }
        private string GetRegularPath(string path)
        {
            return path?.Replace('\\', '/');
        }
    }
}