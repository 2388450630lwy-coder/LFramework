using System.Collections;

using System.Collections.Generic;

using UnityEngine;

using UnityEditor;



namespace UIComponents.Editor

{

    [CustomEditor(typeof(UIContentFit), true)]

    [CanEditMultipleObjects]

    public class UIContentFitEditor : UnityEditor.Editor

    {

        public SerializedProperty fitType;

        public UIContentFit contentFit;



        private UIContentFit.ContentFitType lastFitType;

        private UIContentFit.ContentFitType currentFitType;



        protected virtual void FetchProperties()

        {

            fitType = serializedObject.FindProperty("FitType");



            contentFit = target as UIContentFit;



            lastFitType = contentFit.FitType;

            currentFitType = lastFitType;

        }



        protected virtual void Inspect()

        {

            currentFitType = (UIContentFit.ContentFitType)EditorGUILayout.EnumPopup("布局类型:", currentFitType);

            if (lastFitType != currentFitType)

            {

                contentFit.FitType = currentFitType;

                contentFit.transform.localScale = Vector3.one;

                contentFit.FitContent();



                if (lastFitType == UIContentFit.ContentFitType.FillParent && currentFitType == UIContentFit.ContentFitType.CenterFixSize)

                {

                    var contentImage = contentFit.GetComponent<UnityEngine.UI.Image>();

                    if (contentImage != null)

                    {

                        contentImage.SetNativeSize();

                    }

                }



                lastFitType = currentFitType;

            }

        }



        void OnEnable()

        {

            FetchProperties();

        }



        public override void OnInspectorGUI()

        {

            Inspect();

            if (GUI.changed)

            {

                serializedObject.ApplyModifiedProperties();

                SceneView.RepaintAll();

            }

        }

    }

}