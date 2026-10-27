using UnityEditor;

using UnityEngine;

using UnityEngine.UI;



namespace UIComponents.Editor

{

    internal class UIUnmaskEditor

    {

        [MenuItem("GameObject/UI/Unmask/Tutorial Button")]

        private static void CreateTutorialButton2(MenuCommand menuCommand)

        {

            EditorApplication.ExecuteMenuItem("GameObject/UI/Button");

            var button = Selection.activeGameObject.GetComponent<Button>();

            button.name = "Tutorial Button";



            var unmaskedPanel = CreateUnmaskedPanel(AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"), Image.Type.Sliced);

            var unmask = unmaskedPanel.GetComponentInChildren<Unmask>();

            unmask.fitTarget = button.transform as RectTransform;

            unmask.fitOnLateUpdate = true;



            var screen = unmaskedPanel.transform.Find("Screen").GetComponent<Image>();

            screen.gameObject.AddComponent<UnmaskRaycastFilter>().targetUnmask = unmask;



            Selection.activeGameObject = button.gameObject;

        }



        [MenuItem("GameObject/UI/Unmask/Iris Shot")]

        private static void CreateTransition(MenuCommand menuCommand)

        {

            var unmaskedPanel = CreateUnmaskedPanel(AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"), Image.Type.Simple);

            unmaskedPanel.name = "Iris Shot";

            Selection.activeGameObject = unmaskedPanel;

        }



        private static GameObject CreateUnmaskedPanel(Sprite unmaskSprite, Image.Type spriteType)

        {

            EditorApplication.ExecuteMenuItem("GameObject/UI/Panel");

            var mask = Selection.activeGameObject.AddComponent<Mask>();

            mask.showMaskGraphic = false;

            mask.name = "Unmasked Panel";

            mask.GetComponent<Image>().sprite = null;



            EditorApplication.ExecuteMenuItem("GameObject/UI/Image");

            var unmask = Selection.activeGameObject.AddComponent<Unmask>();

            unmask.name = "Unmask";

            unmask.transform.SetParent(mask.transform);

            unmask.GetComponent<Image>().sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");



            var image = unmask.GetComponent<Image>();

            image.sprite = unmaskSprite;

            image.type = spriteType;



            EditorApplication.ExecuteMenuItem("GameObject/UI/Panel");

            var screen = Selection.activeGameObject.GetComponent<Image>();

            screen.name = "Screen";

            screen.sprite = null;

            screen.color = new Color(0, 0, 0, 0.8f);

            screen.transform.SetParent(mask.transform);



            return mask.gameObject;

        }



        [MenuItem("GameObject/UIComponents/Unmask/UIIrisShot")]

        private static void CreateUITransition(MenuCommand menuCommand)

        {

            var unmaskedPanel = CreateUIUnmaskedPanel(AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"), Image.Type.Simple);

            unmaskedPanel.name = "UIIrisShot";

            Selection.activeGameObject = unmaskedPanel;

        }



        private static GameObject CreateUIUnmaskedPanel(Sprite unmaskSprite, Image.Type spriteType)

        {

            EditorApplication.ExecuteMenuItem("GameObject/UIComponents/UIPanel");

            var mask = Selection.activeGameObject.AddComponent<Mask>();

            mask.showMaskGraphic = false;

            mask.name = "UIUnmaskedPanel";

            mask.GetComponent<UIImage>().sprite = null;



            EditorApplication.ExecuteMenuItem("GameObject/UIComponents/UIImage");

            var unmask = Selection.activeGameObject.AddComponent<Unmask>();

            unmask.name = "UIUnmask";

            unmask.transform.SetParent(mask.transform);

            unmask.GetComponent<UIImage>().sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");



            var image = unmask.GetComponent<UIImage>();

            image.sprite = unmaskSprite;

            image.type = spriteType;



            EditorApplication.ExecuteMenuItem("GameObject/UIComponents/UIPanel");

            var screen = Selection.activeGameObject.GetComponent<UIImage>();

            screen.name = "UIScreen";

            screen.sprite = null;

            screen.color = new Color(0, 0, 0, 0.8f);

            screen.transform.SetParent(mask.transform);



            return mask.gameObject;

        }

    }

}

