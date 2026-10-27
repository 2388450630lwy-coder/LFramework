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

        public static string ExportProtocolBatchFile => Path.Combine(ToolsRoot, "export-protocol.bat");

        public static string StartBatchFile => Path.Combine(ServerRoot, "StartServer.bat");

        public static string StopBatchFile => Path.Combine(ServerRoot, "StopServer.bat");

        public static string MainExecutable => Path.Combine(ServerRoot, "Main", "bin", "Debug", "net10.0", "Main.exe");
    }
}
