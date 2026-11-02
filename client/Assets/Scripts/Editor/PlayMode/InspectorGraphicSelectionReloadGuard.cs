using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Editor.Common
{
    /// <summary>
    /// Unity 6000.4.2 Inspector 在选中 Graphic 时域重载会把 EditorStyles.toolbarButtonRight 置空（UUM-139557）。
    /// 官方在 6000.4.9f1 已回退该改动；升级前在重载/进 Play 前取消这类选中。
    /// </summary>
    [InitializeOnLoad]
    public static class InspectorGraphicSelectionReloadGuard
    {
        static InspectorGraphicSelectionReloadGuard()
        {
            AssemblyReloadEvents.beforeAssemblyReload += DeselectGraphicIfNeeded;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
                DeselectGraphicIfNeeded();
        }

        private static void DeselectGraphicIfNeeded()
        {
            GameObject selected = Selection.activeGameObject;
            if (selected == null || selected.GetComponent<Graphic>() == null)
                return;

            Selection.objects = Array.Empty<UnityEngine.Object>();
        }
    }
}
