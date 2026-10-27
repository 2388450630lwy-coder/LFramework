using System.IO;
using UnityEngine;

namespace Game.Editor.Luban
{
    /// <summary>
    /// Luban 工具与配置相关路径（与 client 同级的 Tables 目录）。
    /// </summary>
    public static class LubanPathSettings
    {
        public const string MenuRoot = "游戏框架/Luban";

        public static string ProjectRoot =>
            Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        /// <summary>trunk/Tables 根目录（与 client 同级）</summary>
        public static string TablesRoot =>
            Path.GetFullPath(Path.Combine(ProjectRoot, "..", "Tables"));

        public static string LubanDllPath =>
            Path.Combine(TablesRoot, "Tools", "Luban", "Luban.dll");

        /// <summary>配置工程根目录：Tables/Excel</summary>
        public static string ConfigRoot =>
            Path.Combine(TablesRoot, "Excel");

        public static string DatasDir =>
            Path.Combine(ConfigRoot, "Data");

        public static string ConfPath =>
            Path.Combine(ConfigRoot, "luban.conf");

        public static string GenBatPath =>
            Path.Combine(ConfigRoot, "gen.bat");

        public static string OutputCodeDir =>
            Path.Combine(ProjectRoot, "Assets", "Scripts", "HotPatch", "Tables");

        public static string OutputDataDir =>
            Path.Combine(ProjectRoot, "Assets", "GameRes", "Table");

        public static string DownloadGuideUrl =>
            "https://github.com/focus-creative-games/luban/releases";
    }
}
