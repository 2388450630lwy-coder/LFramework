using UnityEngine;
using UnityEditor;

namespace UIComponents.UIAnim.Editor
{
    public class UIAnimatorEasePicEditor : EditorWindow
    {
        const string EditorRootPath = "Assets/Scripts/ThirdParty/UIComponents";

        void OnGUI()
        {
            string rootPath = EditorRootPath;
            string path = rootPath + "/UIAnim/Tool/easepic.png";
            Texture2D texture = (Texture2D)AssetDatabase.LoadAssetAtPath(path, typeof(Texture2D));
            EditorGUI.DrawPreviewTexture(new Rect(5, 5, this.maxSize.x - 10, this.maxSize.y - 10), texture);
        }
    }
}
