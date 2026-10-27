using UnityEngine;
using UnityEditor;

namespace UIComponents.UIAnim.Editor
{
    [CustomEditor(typeof(UIAnimatorTotalCommander), true)]
    public class UIAnimatorTotalCommanderEditor : UnityEditor.Editor
    {
        public SerializedProperty aniTarget;

        void OnEnable()
        {
            aniTarget = serializedObject.FindProperty("target");
        }

        public override void OnInspectorGUI()
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("|>", GUILayout.MinWidth(30)))
                ((UIAnimatorTotalCommander)target).EmpPlay();
            if (GUILayout.Button("|<", GUILayout.MinWidth(30)))
                ((UIAnimatorTotalCommander)target).EmpReset();
            if (GUILayout.Button("X", GUILayout.MinWidth(30)))
                ((UIAnimatorTotalCommander)target).EmpStop();
            if (GUILayout.Button(">|", GUILayout.MinWidth(30)))
                ((UIAnimatorTotalCommander)target).EmpFinish();
            if (GUILayout.Button("∞", GUILayout.MinWidth(30)))
                ((UIAnimatorTotalCommander)target).EmpPlayLoop();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (UIAnimatorTotalCommander.CONTROL_CHILD_UIANIMATORS)
                GUILayout.Label("Mode: control self and child UI animators.");
            else
                GUILayout.Label("Mode: control self UI animators only.");
            GUILayout.EndHorizontal();

            if (GUI.changed)
                serializedObject.ApplyModifiedProperties();
        }
    }
}
