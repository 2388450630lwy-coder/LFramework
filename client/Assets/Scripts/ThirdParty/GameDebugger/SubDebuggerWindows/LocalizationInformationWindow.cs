using Game.Core;
using UnityEngine;

namespace Debugger
{
    public class LocalizationInformationWindow : DebuggerWindowBase
    {
        protected override void OnDrawScrollableWindow()
        {
            GUILayout.Label("<b>Localization Information</b>");

            if (LocalizationManager.Instance == null)
            {
                GUILayout.BeginVertical("box");
                DrawItem("Status", "LocalizationManager is not initialized.");
                GUILayout.EndVertical();
                return;
            }

            LocalizationDebugSnapshot snapshot = LocalizationManager.Instance?.GetDebugSnapshot();
            GUILayout.BeginVertical("box");
            DrawItem("Is Ready", snapshot?.IsReady.ToString());
            DrawItem("Current Language", snapshot?.CurrentLanguage.ToString());
            DrawItem("Language Code", snapshot?.CurrentLanguageCode);
            DrawItem("Export Code Count", snapshot?.ExportCodeCount.ToString());
            DrawItem("Row Count", snapshot?.RowCount.ToString());
            DrawItem("LocalizeText Count", snapshot?.RegisteredLocalizeTextCount.ToString());
            DrawItem("Missing Key Warnings", snapshot?.MissingKeyWarningCount.ToString());
            GUILayout.EndVertical();

#if DEVELOPMENT_BUILD || UNITY_EDITOR
            GUILayout.Space(8f);
            GUILayout.Label("<b>Quick Switch</b>");
            if (GUILayout.Button("简体中文"))
                LocalizationManager.Instance?.SetLanguage(GameLanguage.ZhCN);
            if (GUILayout.Button("繁體中文"))
                LocalizationManager.Instance?.SetLanguage(GameLanguage.ZhTW);
            if (GUILayout.Button("English"))
                LocalizationManager.Instance.SetLanguage(GameLanguage.En);
            if (GUILayout.Button("한국어"))
                LocalizationManager.Instance.SetLanguage(GameLanguage.Ko);
#endif
        }
    }
}
