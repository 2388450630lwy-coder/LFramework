using System.Collections;

using System.Collections.Generic;

using UnityEngine;

using UnityEditor;



namespace UIComponents.Editor

{

    [CustomEditor(typeof(UISafeAdjust), true)]

    public class UISafeAdjustEditor : UnityEditor.Editor

    {

        public override void OnInspectorGUI()

        {

            if (GUILayout.Button("刷新安全区"))

            {

                var safeAdjust = target as UISafeAdjust;

                safeAdjust.AdjustSafeSize();



                serializedObject.ApplyModifiedProperties();

                SceneView.RepaintAll();

            }

        }

    }

}