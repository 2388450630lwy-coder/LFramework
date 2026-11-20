using System.IO;
using UnityEngine;

namespace Game.Editor.Server
{
    /// <summary>
    /// trunk 内 Fantasy 相关路径（client 与 Server、Tools 为同级目录）。
    /// </summary>
    public static class FantasyServerPaths
    {
        public const string MenuRoot = "游戏框架/服务器";

        public const string WindowMenuPath = MenuRoot + "/服务器工具";

        public static string TrunkRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));

        public static string ToolsRoot => Path.Combine(TrunkRoot, "Tools");

        public static string ServerRoot => Path.Combine(TrunkRoot, "Server");

        public static string NetworkProtocolRoot => Path.Combine(ToolsRoot, "NetworkProtocol");

        public static string ExportProtocolScriptFile => Path.Combine(ToolsRoot,
            Application.platform == RuntimePlatform.WindowsEditor ? "export-protocol.bat" : "export-protocol.sh");

        public static string StartScriptFile => Path.Combine(ServerRoot,
            Application.platform == RuntimePlatform.WindowsEditor ? "StartServer.bat" : "StartServer.sh");

        public static string StopScriptFile => Path.Combine(ServerRoot,
            Application.platform == RuntimePlatform.WindowsEditor ? "StopServer.bat" : "StopServer.sh");

        public static string MainExecutable => Path.Combine(ServerRoot, "Main", "bin", "Debug", "net10.0",
            Application.platform == RuntimePlatform.WindowsEditor ? "Main.exe" : "Main");
    }
}
