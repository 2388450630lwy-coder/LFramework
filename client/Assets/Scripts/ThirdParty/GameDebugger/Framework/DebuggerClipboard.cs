using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Debugger
{
    public static class DebuggerClipboard
    {
        public static void Copy(string text)
        {
            if (string.IsNullOrEmpty(text))
                return;
#if UNITY_EDITOR
            if (Application.isPlaying && WhosyourDaddy.Instance != null)
                WhosyourDaddy.Instance.CopyToClipboard(text);
            else
                EditorGUIUtility.systemCopyBuffer = text;
#else
            WhosyourDaddy.Instance?.CopyToClipboard(text);
#endif
        }
    }
}
