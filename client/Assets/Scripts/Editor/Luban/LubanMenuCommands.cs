using UnityEditor;

namespace Game.Editor.Luban
{
    /// <summary>
    /// 快捷菜单：打开 Datas / 生成目录。
    /// </summary>
    public static class LubanMenuCommands
    {
        [MenuItem(LubanPathSettings.MenuRoot + "/打开 Data 目录", false, 200)]
        public static void OpenDatas()
        {
            EditorUtility.RevealInFinder(LubanPathSettings.DatasDir);
        }

        [MenuItem(LubanPathSettings.MenuRoot + "/打开输出代码目录", false, 201)]
        public static void OpenOutputCode()
        {
            System.IO.Directory.CreateDirectory(LubanPathSettings.OutputCodeDir);
            EditorUtility.RevealInFinder(LubanPathSettings.OutputCodeDir);
        }

        [MenuItem(LubanPathSettings.MenuRoot + "/打开输出数据目录", false, 202)]
        public static void OpenOutputData()
        {
            System.IO.Directory.CreateDirectory(LubanPathSettings.OutputDataDir);
            EditorUtility.RevealInFinder(LubanPathSettings.OutputDataDir);
        }

        [MenuItem(LubanPathSettings.MenuRoot + "/打开 Luban 下载页", false, 300)]
        public static void OpenDownload()
        {
            UnityEngine.Application.OpenURL(LubanPathSettings.DownloadGuideUrl);
        }
    }
}
