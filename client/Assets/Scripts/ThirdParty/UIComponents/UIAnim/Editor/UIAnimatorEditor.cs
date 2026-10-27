using UnityEngine;
using UnityEditor;

namespace UIComponents.UIAnim.Editor
{
    [CustomEditor(typeof(UIAnimator), true)]
    [CanEditMultipleObjects]
    public abstract class UIAnimatorEditor : UnityEditor.Editor
    {
        public SerializedProperty
            aniTarget,
            loopMode,
            autoPlay,
            delay, length, interval,
            interpolateMode,
            easeTypes, curves;
        public UIAnimator animator;

        protected virtual void FetchProperties()
        {
            aniTarget = serializedObject.FindProperty("target");
            loopMode = serializedObject.FindProperty("LoopMode");
            autoPlay = serializedObject.FindProperty("AutoPlay");
            delay = serializedObject.FindProperty("AnimationDelay");
            length = serializedObject.FindProperty("AnimationLength");
            interval = serializedObject.FindProperty("LoopInterval");
            interpolateMode = serializedObject.FindProperty("InterpolateMode");
            easeTypes = serializedObject.FindProperty("EaseTypes");
            curves = serializedObject.FindProperty("curves");
            animator = target as UIAnimator;
        }

        protected virtual void Inspect()
        {
            // 编辑模式下预览：播放 / 重置 / 停止等
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("|>", GUILayout.MinWidth(30)))
                foreach (Object t in targets)
                    ((UIAnimator)t).EmpPlay();
            if (GUILayout.Button("|<", GUILayout.MinWidth(30)))
                foreach (Object t in targets)
                    ((UIAnimator)t).EmpReset();
            if (GUILayout.Button("X", GUILayout.MinWidth(30)))
                foreach (Object t in targets)
                    ((UIAnimator)t).EmpStop();
            if (GUILayout.Button(">|", GUILayout.MinWidth(30)))
                foreach (Object t in targets)
                    ((UIAnimator)t).EmpFinish();
            if (GUILayout.Button("\u221e", GUILayout.MinWidth(30)))
                foreach (Object t in targets)
                    ((UIAnimator)t).EmpPlayLoop();
            GUILayout.EndHorizontal();
            // 动画 Target
            GUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(aniTarget);
            GUILayout.EndHorizontal();
            EditorGUILayout.PropertyField(loopMode);
            // Delay / Length / Interval
            GUILayout.BeginHorizontal();
            GUILayout.Label("Delay");
            GUILayout.Label("Length");
            GUILayout.Label("Interval");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(delay, GUIContent.none, GUILayout.MinWidth(30));
            EditorGUILayout.PropertyField(length, GUIContent.none, GUILayout.MinWidth(30));
            if (loopMode.enumValueIndex == (int)UIAnimator.ELoopMode.ONCE)
            {
                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.PropertyField(interval, GUIContent.none, GUILayout.MinWidth(30));
                EditorGUI.EndDisabledGroup();
            }
            else
            {
                EditorGUILayout.PropertyField(interval, GUIContent.none, GUILayout.MinWidth(30));
            }
            GUILayout.EndHorizontal();
            GUIStyle splitStyle = new GUIStyle();
            splitStyle.fixedHeight = 10;
            GUILayout.BeginHorizontal(splitStyle);
            GUILayout.Label("");
            GUILayout.EndHorizontal();
            // 插值方式
            GUILayout.BeginHorizontal();
                GUILayout.Label("Ease Type");
            EditorGUILayout.PropertyField(interpolateMode, GUIContent.none);
            if (GUILayout.Button("?", GUILayout.Width(20)))
            {
                UIAnimatorEasePicEditor window = EditorWindow.GetWindowWithRect<UIAnimatorEasePicEditor>(new Rect(0, 0, 876 + 10, 622 + 10));
                window.titleContent = new GUIContent("Ease Chart");
                window.Show();
            }
            GUILayout.EndHorizontal();
            if (animator.InterpolateMode == UIAnimator.EInterpolateMode.Ease)
            {
                // 统一 Ease 类型
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("Ease Type");
                SerializedProperty ease1Type = easeTypes.GetArrayElementAtIndex(0);
                EditorGUILayout.PropertyField(ease1Type, GUIContent.none);
                if (GUILayout.Button("?", GUILayout.Width(20)))
                {
                    UIAnimatorEasePicEditor window = EditorWindow.GetWindowWithRect<UIAnimatorEasePicEditor>(new Rect(0, 0, 876 + 10, 622 + 10));
                    window.titleContent = new GUIContent("Ease Chart");
                    window.Show();
                }
                EditorGUILayout.EndHorizontal();
            }
            else if (animator.InterpolateMode == UIAnimator.EInterpolateMode.IndependentEase)
            {
                // 各通道独立 Ease
                for (int i = 0; i < easeTypes.arraySize; i++)
                {
                    EditorGUILayout.BeginHorizontal();
                    string curveName = GetCurveName(i);
                    GUILayout.Label(curveName);
                    SerializedProperty easeType = easeTypes.GetArrayElementAtIndex(i);
                    EditorGUILayout.PropertyField(easeType, GUIContent.none);
                    EditorGUILayout.EndHorizontal();
                }
            }
            else
            {
                // 自定义曲线
                for (int i = 0; i < curves.arraySize; i++)
                {
                    EditorGUILayout.BeginHorizontal();
                    string curveName = GetCurveName(i);
                    GUILayout.Label(curveName);
                    SerializedProperty curveWrapper = curves.GetArrayElementAtIndex(i);
                    SerializedProperty curve = curveWrapper.FindPropertyRelative("Curve");
                    EditorGUILayout.PropertyField(curve, GUIContent.none);
                    if (GUILayout.Button(new GUIContent("#", "Copy to other curves"), EditorStyles.miniButton, GUILayout.Width(20)))
                    {
                        for (int j = 0; j < curves.arraySize; j++)
                        {
                            if (i == j)
                                continue;
                            SerializedProperty anotherWrapper = curves.GetArrayElementAtIndex(j);
                            SerializedProperty anotherCurve = anotherWrapper.FindPropertyRelative("Curve");
                            anotherCurve.animationCurveValue = new AnimationCurve(curve.animationCurveValue.keys);
                        }
                    }
                    EditorGUILayout.EndHorizontal();
                }
            }
            GUILayout.BeginHorizontal(splitStyle);
            GUILayout.Label("");
            GUILayout.EndHorizontal();
        }

        protected abstract string GetCurveName(int curveIndex);
        void OnEnable()
        {
            FetchProperties();
        }

        public override void OnInspectorGUI()
        {
           if(  DrawBeginHeaderGroup())
            {
                EditorGUILayout.BeginVertical(GUI.skin.box);
                Inspect();
                EditorGUILayout.EndVertical();
            }
             DrawEndHeaderGroup();
            if (GUI.changed)
                serializedObject.ApplyModifiedProperties();
        }

        private bool DrawBeginHeaderGroup()
        {
            UIAnimator uiAnimator = target as UIAnimator;
            Object targetObj = aniTarget.objectReferenceValue;
            EditorGUILayout.BeginHorizontal();
            uiAnimator.expand = EditorGUILayout.BeginFoldoutHeaderGroup(uiAnimator.expand, targetObj != null ? targetObj.name : "Target Not Set");
            uiAnimator.inspectBgColor = EditorGUILayout.ColorField(uiAnimator.inspectBgColor, GUILayout.Width(40f));
            EditorGUILayout.EndHorizontal();
            GUI.color = uiAnimator.inspectBgColor;
            return uiAnimator.expand;
        }

        private void DrawEndHeaderGroup()
        {
            UIAnimator uiAnimator = target as UIAnimator;
            EditorGUILayout.EndFoldoutHeaderGroup();
            GUI.color = uiAnimator.inspectDefaultColor;
        }
    }
}
