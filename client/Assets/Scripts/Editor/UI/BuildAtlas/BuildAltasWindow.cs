using Game.Editor.Common;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.BuildAtlas
{
    /// <summary>
    /// UI 图集生成窗口。
    /// </summary>
    public sealed class BuildAltasWindow : GameEditorWindow
    {
        private const string MenuPath = "游戏框架/UI/生成图集";
        private const string WindowTitle = "生成图集";

        private bool _isSkipMd5ForceToBuild;
        private bool _isFirstOpen = true;
        private DefaultAsset _selectAsset;

        [MenuItem(MenuPath, false, 200)]
        private static void OpenWindow()
        {
            var window = GetWindow<BuildAltasWindow>();
            window.titleContent = new GUIContent(WindowTitle);
            window.minSize = window.MinWindowSize;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            titleContent = new GUIContent(WindowTitle);
        }

        protected override void DrawToolbar()
        {
            EditorToolbar.Draw(() =>
            {
                using (new EditorGUI.DisabledScope(_selectAsset == null))
                {
                    if (EditorToolbar.Button("生成图集", 72f))
                        RunBuild();
                }

                EditorToolbar.Space();
                if (EditorToolbar.Button("清空输出", 72f))
                    BuildAltasHelper.RemoveTrashFile();
            });
        }

        protected override void DrawContent()
        {
            EditorPane.DrawHeader("图集源");
            using (EditorPane.BeginBox())
            {
                _isSkipMd5ForceToBuild = EditorGUILayout.ToggleLeft("跳过 MD5 校验并强制重建", _isSkipMd5ForceToBuild);

                if (_isFirstOpen)
                {
                    _selectAsset = AssetDatabase.LoadAssetAtPath<DefaultAsset>(BuildAltasHelper.OriginAtlasPicFoldPath);
                    _isFirstOpen = false;
                }

                _selectAsset = (DefaultAsset)EditorGUILayout.ObjectField(
                    "源文件夹", _selectAsset, typeof(DefaultAsset), false);

                if (_selectAsset == null)
                {
                    EditorGUILayout.HelpBox(
                        $"请选择 {BuildAltasHelper.OriginAtlasPicFoldPath} 下的子文件夹，或选中根目录以全量生成。",
                        MessageType.Info);
                }
            }
        }

        protected override void DrawStatusBar()
        {
            EditorStatusBar.Draw("就绪", extra: $"输出：{BuildAltasHelper.AtlasResPath}");
        }

        private void RunBuild()
        {
            if (_selectAsset == null)
            {
                EditorUtility.DisplayDialog("错误", "请选择要生成图集的文件夹", "确定");
                return;
            }

            Selection.activeObject = _selectAsset;
            BuildAltasHelper.ScanSelectedFoldsActiveByWindow(_isSkipMd5ForceToBuild);
            _isFirstOpen = true;
            Close();
        }
    }
}
