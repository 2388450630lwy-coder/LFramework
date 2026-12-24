#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Core.UI.View
{
    [DisallowMultipleComponent]
    [AddComponentMenu("UI/GUIBinding")]
    public sealed class GUIBinding : MonoBehaviour
    {
        [Serializable]
        public sealed class Entry
        {
            public string FieldName;
            public UnityEngine.Object Target;
        }

        public string GuiClass;
        public List<Entry> Entries = new();

        private void Reset()
        {
            string suffix = name.Substring(name.LastIndexOf(']') + 1);
            GuiClass = suffix.EndsWith("GUI", StringComparison.Ordinal) ? suffix : suffix + "GUI";
        }

        private void OnValidate()
        {
            if (UnityEditor.EditorUtility.IsPersistent(this) && (hideFlags & HideFlags.DontSaveInBuild) == 0)
                hideFlags |= HideFlags.DontSaveInBuild;
        }
    }
}
#endif
