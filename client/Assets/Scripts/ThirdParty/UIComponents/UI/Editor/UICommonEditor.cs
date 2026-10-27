using System;

using System.Collections;

using System.Collections.Generic;

using System.Reflection;

using System.Reflection.Emit;

using UnityEditor;

using UnityEditor.Experimental.SceneManagement;

using UnityEditor.SceneManagement;

using UnityEngine;

using UnityEngine.UI;



namespace UIComponents.Editor

{

    public class UICommonEditor

    {

        //-------------------------------------------- UI --------------------------------------------------------//





        [MenuItem("GameObject/UIComponents/UIText", priority = 0)]

        public static void SetUIText(MenuCommand menuCommand)

        {

            var newObj = GetUIOriginPrefab("OriginUIText");

            newObj.name = "UIText";

            PlaceUIElement(newObj, menuCommand);





        }



        [MenuItem("GameObject/UIComponents/UIText - TextMeshPro", priority = 0)]

        public static void SetUITmp(MenuCommand menuCommand)

        {

            var newObj = GetUIOriginPrefab("OriginUIText-TMP");

            newObj.name = "UIText(TMP)";

            PlaceUIElement(newObj, menuCommand);

        }



        [MenuItem("GameObject/UIComponents/UIPanel", priority = 0)]

        static public void SetUIPanel(MenuCommand menuCommand)

        {

            var newObj = GetUIOriginPrefab("OriginUIImage");

            newObj.name = "UIPanel";

            PlaceUIElement(newObj, menuCommand);



            // Panel is special, we need to ensure there's no padding after repositioning.

            RectTransform rect = newObj.GetComponent<RectTransform>();

            rect.anchoredPosition = Vector2.zero;

            rect.sizeDelta = Vector2.zero;



            rect.anchorMin = new Vector2(0, 0);

            rect.anchorMax = new Vector2(1, 1);

        }



        [MenuItem("GameObject/UIComponents/UIImage", priority = 0)]

        public static void SetUIImage(MenuCommand menuCommand)

        {

            var newObj = GetUIOriginPrefab("OriginUIImage");

            newObj.name = "UIImage";

            PlaceUIElement(newObj, menuCommand);

        }



        [MenuItem("GameObject/UIComponents/UIRawImage", priority = 0)]

        public static void SetUIRawImage(MenuCommand menuCommand)

        {

            var newObj = GetUIOriginPrefab("OriginUIRawImage");

            newObj.name = "UIRawImage";

            PlaceUIElement(newObj, menuCommand);

        }



        [MenuItem("GameObject/UIComponents/UIImageGuideMask", priority = 0)]

        public static void SetUIImageGuideMask(MenuCommand menuCommand)

        {

            var newObj = GetUIOriginPrefab("OriginUIImageGuideMask");

            newObj.name = "UIImageGuideMask";

            PlaceUIElement(newObj, menuCommand);

        }





        [MenuItem("GameObject/UIComponents/UI Particle System(Empty)", priority = 0)]

        public static void SetUIEmptyParticle(MenuCommand menuCommand)

        {

            var newObj = GetUIOriginPrefab("OriginUIParticle");

            newObj.name = "UIParticle";

            PlaceUIElement(newObj, menuCommand);

            GameObject.DestroyImmediate(newObj.transform.GetChild(0).gameObject);

        }



        [MenuItem("GameObject/UIComponents/UI Particle System", priority = 0)]

        public static void SetUIParticle(MenuCommand menuCommand)

        {

            var newObj = GetUIOriginPrefab("OriginUIParticle");

            newObj.name = "UIParticle";

            PlaceUIElement(newObj, menuCommand);

        }







        [MenuItem("GameObject/UIComponents/UIButton", priority = 0)]

        public static void SetUIButton(MenuCommand menuCommand)

        {



            var newObj = GetUIOriginPrefab("OriginUIButton");

            newObj.name = "UIButton";

            PlaceUIElement(newObj, menuCommand);

        }



        [MenuItem("GameObject/UIComponents/UIButton - TextMeshPro", priority = 0)]

        public static void SetUITMPButton(MenuCommand menuCommand)

        {



            var newObj = GetUIOriginPrefab("OriginUIButton-TMP");

            newObj.name = "UIButton";

            PlaceUIElement(newObj, menuCommand);

        }









        [MenuItem("GameObject/UIComponents/UIInputField", priority = 0)]

        public static void SetUIInput(MenuCommand menuCommand)

        {



            var newObj = GetUIOriginPrefab("OriginUIInputField");

            newObj.name = "UIInputField";

            PlaceUIElement(newObj, menuCommand);

        }







        [MenuItem("GameObject/UIComponents/UIInputField - TextMeshPro", priority = 0)]

        public static void SetUITmpInput(MenuCommand menuCommand)

        {



            var newObj = GetUIOriginPrefab("OriginUIInputField-TMP");

            newObj.name = "UIInputField(TMP)";

            PlaceUIElement(newObj, menuCommand);

        }







        [MenuItem("GameObject/UIComponents/UIToggle", priority = 0)]

        public static void SetUIToggle(MenuCommand menuCommand)

        {



            var newObj = GetUIOriginPrefab("OriginUIToggle");

            newObj.name = "UIToggle";

            PlaceUIElement(newObj, menuCommand);

        }



        [MenuItem("GameObject/UIComponents/UIToggle - TextMeshPro", priority = 0)]

        public static void SetUITmpToggle(MenuCommand menuCommand)

        {



            var newObj = GetUIOriginPrefab("OriginUIToggle-TMP");

            newObj.name = "UIToggle(TMP)";

            PlaceUIElement(newObj, menuCommand);

        }







        [MenuItem("GameObject/UIComponents/UISlider", priority = 0)]

        public static void SetUISlider(MenuCommand menuCommand)

        {

            var newObj = GetUIOriginPrefab("OriginUISlider");

            newObj.name = "UISlider";

            PlaceUIElement(newObj, menuCommand);

        }





        [MenuItem("GameObject/UIComponents/UIDropdown", priority = 0)]

        public static void SetUIDropdown(MenuCommand menuCommand)

        {

            var newObj = GetUIOriginPrefab("OriginUIDropdown");

            newObj.name = "UIDropdown";

            PlaceUIElement(newObj, menuCommand);

        }





        [MenuItem("GameObject/UIComponents/UIDropdown - TextMeshPro", priority = 0)]

        public static void SetUITmpDropdown(MenuCommand menuCommand)

        {

            var newObj = GetUIOriginPrefab("OriginUIDropdown-TMP");

            newObj.name = "UIDropdown(TMP)";

            PlaceUIElement(newObj, menuCommand);

        }







        [MenuItem("GameObject/UIComponents/UIScrollbar", priority = 0)]

        public static void SetUIScrollbar(MenuCommand menuCommand)

        {

            var newObj = GetUIOriginPrefab("OriginUIScrollbar");

            newObj.name = "UIScrollbar";

            PlaceUIElement(newObj, menuCommand);

        }



        [MenuItem("GameObject/UIComponents/UIScrollView", priority = 0)]

        public static void SetUIScrollView(MenuCommand menuCommand)

        {

            var newObj = GetUIOriginPrefab("OriginUIScrollView");

            newObj.name = "UIScrollView";

            PlaceUIElement(newObj, menuCommand);

        }



        [MenuItem("GameObject/UIComponents/UICanvas", priority = 0)]

        public static void SetUICanvas(MenuCommand menuCommand)

        {

            CreateNewUI(menuCommand);

        }





        [MenuItem("GameObject/UIComponents/Event System", priority = 0)]

        public static void CreateEventSystem(MenuCommand menuCommand)

        {

            GameObject parent = menuCommand.context as GameObject;

            CreateEventSystem(true, parent);

        }





        public static GameObject GetUIOriginPrefab(string name)

        {

            string path = string.Format("{0}/{1}.prefab", UISettings.UIObjectPath, name);

            var obj = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            var newObj = GameObject.Instantiate(obj) as GameObject;

            newObj.transform.localPosition = Vector3.zero;

            newObj.transform.localRotation = Quaternion.identity;

            newObj.transform.localScale = Vector3.one;

            return newObj;

        }









        #region 创建UI时自动适配一些内容

        private static void PlaceUIElement(GameObject element, MenuCommand menuCommand)

        {

            if (element.GetComponent<RectTransform>() == null)

                element.AddComponent<RectTransform>();



            GameObject parent = menuCommand.context as GameObject;

            if (parent == null)

            {

                parent = GetOrCreateCanvasGameObject();

                // If in Prefab Mode, Canvas has to be part of Prefab contents,

                // otherwise use Prefab root instead.

                PrefabStage prefabStage = PrefabStageUtility.GetCurrentPrefabStage();

                if (prefabStage != null && !prefabStage.IsPartOfPrefabContents(parent))

                    parent = prefabStage.prefabContentsRoot;

            }



            if (parent.GetComponentsInParent<Canvas>(true).Length == 0)

            {

                // Create canvas under context GameObject,

                // and make that be the parent which UI element is added under.

                GameObject canvas = CreateNewUI();

                canvas.transform.SetParent(parent.transform, false);

                parent = canvas;

            }

            // Setting the element to be a child of an element already in the scene should

            // be sufficient to also move the element to that scene.

            // However, it seems the element needs to be already in its destination scene when the

            // RegisterCreatedObjectUndo is performed; otherwise the scene it was created in is dirtied.

            //UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(element, parent.scene);



            Undo.RegisterCreatedObjectUndo(element, "Create " + element.name);



            if (element.transform.parent == null)

            {

                Undo.SetTransformParent(element.transform, parent.transform, "Parent " + element.name);

            }



            GameObjectUtility.EnsureUniqueNameForSibling(element);



            // We have to fix up the undo name since the name of the object was only known after reparenting it.

            Undo.SetCurrentGroupName("Create " + element.name);



            GameObjectUtility.SetParentAndAlign(element, parent);

            Selection.activeGameObject = element;

        }





        static public GameObject CreateNewUI(MenuCommand command = null)

        {

            // Root for the UI

            var root = new GameObject("UICanvas");

            root.layer = LayerMask.NameToLayer("UI");

            Canvas canvas = root.AddComponent<Canvas>();

            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            root.AddComponent<UICanvasScaler>();

            root.AddComponent<GraphicRaycaster>();



            if (command != null)

            {

                GameObject parent = command.context as GameObject;

                if (parent != null)

                    GameObjectUtility.SetParentAndAlign(root, parent);

                Selection.activeGameObject = root;

            }





            // Works for all stages.

            StageUtility.PlaceGameObjectInCurrentStage(root);

            bool customScene = false;

            PrefabStage prefabStage = PrefabStageUtility.GetCurrentPrefabStage();

            if (prefabStage != null)

            {

                root.transform.SetParent(prefabStage.prefabContentsRoot.transform, false);

                customScene = true;

            }



            Undo.RegisterCreatedObjectUndo(root, "Create " + root.name);



            // If there is no event system add one...

            // No need to place event system in custom scene as these are temporary anyway.

            // It can be argued for or against placing it in the user scenes,

            // but let's not modify scene user is not currently looking at.

            if (!customScene)

                CreateEventSystem(false);

            return root;

        }







        static public GameObject GetOrCreateCanvasGameObject()

        {

            GameObject selectedGo = Selection.activeGameObject;



            // Try to find a gameobject that is the selected GO or one if its parents.

            Canvas canvas = (selectedGo != null) ? selectedGo.GetComponentInParent<Canvas>() : null;

            if (IsValidCanvas(canvas))

                return canvas.gameObject;



            // No canvas in selection or its parents? Then use any valid canvas.

            // We have to find all loaded Canvases, not just the ones in main scenes.

            Canvas[] canvasArray = StageUtility.GetCurrentStageHandle().FindComponentsOfType<Canvas>();

            for (int i = 0; i < canvasArray.Length; i++)

                if (IsValidCanvas(canvasArray[i]))

                    return canvasArray[i].gameObject;



            // No canvas in the scene at all? Then create a new one.

            return CreateNewUI();

        }





        static bool IsValidCanvas(Canvas canvas)

        {

            if (canvas == null || !canvas.gameObject.activeInHierarchy)

                return false;



            // It's important that the non-editable canvas from a prefab scene won't be rejected,

            // but canvases not visible in the Hierarchy at all do. Don't check for HideAndDontSave.

            if (EditorUtility.IsPersistent(canvas) || (canvas.hideFlags & HideFlags.HideInHierarchy) != 0)

                return false;



            if (StageUtility.GetStageHandle(canvas.gameObject) != StageUtility.GetCurrentStageHandle())

                return false;



            return true;

        }





        private static void CreateEventSystem(bool select)

        {

            CreateEventSystem(select, null);

        }



        private static void CreateEventSystem(bool select, GameObject parent)

        {

            StageHandle stage = parent == null ? StageUtility.GetCurrentStageHandle() : StageUtility.GetStageHandle(parent);

            var esys = stage.FindComponentOfType<UnityEngine.EventSystems.EventSystem>();

            if (esys == null)

            {

                var eventSystem = new GameObject("EventSystem");

                if (parent == null)

                    StageUtility.PlaceGameObjectInCurrentStage(eventSystem);

                else

                    GameObjectUtility.SetParentAndAlign(eventSystem, parent);

                esys = eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();

                eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();



                Undo.RegisterCreatedObjectUndo(eventSystem, "Create " + eventSystem.name);

            }



            if (select && esys != null)

            {

                Selection.activeGameObject = esys.gameObject;

            }

        }



        #endregion

    }

}