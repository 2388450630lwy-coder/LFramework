using System.Collections;

using System.Collections.Generic;

using UnityEngine;

using UnityEditor;



namespace UIComponents.Editor

{

    [CustomEditor(typeof(UIBgFit), true)]

    [CanEditMultipleObjects]

    public class UIBgFitEditor : UnityEditor.Editor

    {

        public SerializedProperty fitType;

        public UIBgFit bgFit;



        private UIBgFit.BgFitType lastFitType;

        private UIBgFit.BgFitType currentFitType;



        protected virtual void FetchProperties()

        {

            fitType = serializedObject.FindProperty("FitType");



            bgFit = target as UIBgFit;



            lastFitType = bgFit.FitType;

            currentFitType = lastFitType;



            //Debug.LogError("Screen width:" + Screen.width + " height:" + Screen.height);



            if (!Application.isPlaying)

            {

                // 非运行模式下：根据类型设置编辑模式下ui分辨率，按照和交互中台的约定，使用1920*1080来开发

                if (UISettings.IsLandScape)

                {

                    UISettings.UIScreenSize = new Vector2(1920, 1080);

                }

                else

                {

                    UISettings.UIScreenSize = new Vector2(1080, 1920);

                }

            }

        }



        protected virtual void Inspect()

        {

            currentFitType = (UIBgFit.BgFitType)EditorGUILayout.EnumPopup("布局类型:", currentFitType);

            if (lastFitType != currentFitType)

            {

                bgFit.FitType = currentFitType;

                bgFit.transform.localScale = Vector3.one;

                bgFit.FitBg();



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