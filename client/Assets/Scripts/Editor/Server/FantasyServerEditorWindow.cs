using Game.Editor.Common;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Server
{
    /// <summary>
    /// Gate 服务器与网络协议相关工具。
    /// </summary>
    public sealed class FantasyServerEditorWindow : GameEditorWindow
    {
        private const string WindowTitle = "服务器窗口";
        private const float ToolbarGateButtonWidth = 50f;
        private const float ToolbarExportButtonWidth = 72f;
        private const float PathLabelWidth = 72f;
        private const float PathGroupSpacing = 4f;
        private const float LogHeight = 140f;

        private readonly EditorSession _session = new EditorSession();
        private Vector2 _contentScroll;
        private Vector2 _logScroll;
        private string _exportLog = string.Empty;
        private bool _isBusy;

        private IEditorCommand _startCommand;
        private IEditorCommand _stopCommand;
        private IEditorCommand _exportCommand;

        [MenuItem(FantasyServerPaths.WindowMenuPath, false, 100)]
        public static void Open()
        {
            var window = GetWindow<FantasyServerEditorWindow>();
            window.titleContent = new GUIContent(WindowTitle);
            window.minSize = window.MinWindowSize;
            window.Show();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            titleContent = new GUIContent(WindowTitle);
            _startCommand = new EditorCommand("启动", OnStartGate, CanStartGate);
            _stopCommand = new EditorCommand("停止", OnStopGate, CanStopGate);
            _exportCommand = new EditorCommand("导出协议", OnExportProtocol, CanExportProtocol);
            _session.SetPresentation("就绪", FantasyServerPaths.TrunkRoot);
        }

        protected override void DrawToolbar()
        {
            EditorToolbar.Draw(() =>
            {
                EditorToolbar.Command(_startCommand, ToolbarGateButtonWidth);
                EditorToolbar.Command(_stopCommand, ToolbarGateButtonWidth);
                EditorToolbar.Space();
                EditorToolbar.Command(_exportCommand, ToolbarExportButtonWidth);
            });
        }

        protected override void DrawContent()
        {
            _contentScroll = EditorGUILayout.BeginScrollView(_contentScroll, GUILayout.ExpandHeight(true));
            EditorPane.DrawHeader("工作区路径");
            using (EditorPane.BeginBox(expandHeight: false))
            {
                DrawPathRow("Trunk", FantasyServerPaths.TrunkRoot);
                DrawPathGroup("Gate 服务器");
                DrawPathRow("Server", FantasyServerPaths.ServerRoot);
                DrawPathRow("启动脚本", FantasyServerPaths.StartScriptFile);
                DrawPathRow("停止脚本", FantasyServerPaths.StopScriptFile);
                DrawPathRow("主程序", FantasyServerPaths.MainExecutable);
                DrawPathGroup("网络协议");
                DrawPathRow("Tools", FantasyServerPaths.ToolsRoot);
                DrawPathRow("协议目录", FantasyServerPaths.NetworkProtocolRoot);
                DrawPathRow("导出脚本", FantasyServerPaths.ExportProtocolBatchFile);

                if (!FantasyServerOperations.CanExportNetworkProtocol())
                {
                    EditorGUILayout.HelpBox(
                        $"未找到导出脚本：{FantasyServerPaths.ExportProtocolBatchFile}",
                        MessageType.Warning);
                }
            }

            EditorGUILayout.EndScrollView();
        }

        protected override void DrawAfterBody()
        {
            DrawExportLogPanel();
        }

        protected override void DrawStatusBar()
        {
            EditorStatusBar.Draw(_session);
        }

        private void DrawExportLogPanel()
        {
            EditorPane.DrawHeader("导出日志");
            using (EditorPane.BeginBox(expandHeight: false))
            {
                if (string.IsNullOrEmpty(_exportLog))
                {
                    EditorGUILayout.HelpBox("在工具栏点击「导出协议」后，输出会显示在此处。", MessageType.Info);
                    return;
                }

                _logScroll = EditorGUILayout.BeginScrollView(_logScroll, GUILayout.Height(LogHeight));
                EditorGUILayout.SelectableLabel(_exportLog, EditorStyles.wordWrappedLabel, GUILayout.ExpandWidth(true));
                EditorGUILayout.EndScrollView();
            }
        }

        private void OnStartGate()
        {
            bool isStarted = FantasyServerOperations.StartGateServer();
            _session.SetPresentation(isStarted ? "已打开 Gate 服务器启动脚本" : "启动脚本执行失败",
                FantasyServerPaths.ServerRoot, errorCount: isStarted ? 0 : 1);
        }

        private async void OnStopGate()
        {
            _isBusy = true;
            _session.SetPresentation("正在停止 Gate 服务器…", FantasyServerPaths.ServerRoot);
            Repaint();
            try
            {
                bool isStopped = await FantasyServerOperations.StopGateServerAsync();
                _session.SetPresentation(isStopped ? "Gate 服务器已停止" : "停止失败，详见 Console",
                    FantasyServerPaths.ServerRoot, errorCount: isStopped ? 0 : 1);
            }
            finally
            {
                _isBusy = false;
                Repaint();
            }
        }

        private void OnExportProtocol()
        {
            if (_isBusy)
                return;

            _isBusy = true;
            _session.SetPresentation("正在导出网络协议…", FantasyServerPaths.ToolsRoot);
            Repaint();

            try
            {
                EditorUtility.DisplayProgressBar("导出网络协议", "正在运行 export-protocol.bat…", 0.5f);
                FantasyServerExportResult result =
                    FantasyServerOperations.ExportNetworkProtocol(showSuccessDialog: true);
                _exportLog = result.LogText;
                string status = result.Success ? "协议导出成功" : $"协议导出失败 (exit {result.ExitCode})";
                _session.SetPresentation(status, FantasyServerPaths.ToolsRoot, errorCount: result.Success ? 0 : 1);
            }
            finally
            {
                _isBusy = false;
                EditorUtility.ClearProgressBar();
                Repaint();
            }
        }

        private bool CanStartGate()
        {
            return !_isBusy && FantasyServerOperations.CanStartGateServer();
        }

        private bool CanStopGate()
        {
            return !_isBusy && FantasyServerOperations.CanStopGateServer();
        }

        private bool CanExportProtocol()
        {
            return !_isBusy && FantasyServerOperations.CanExportNetworkProtocol();
        }

        private static void DrawPathGroup(string title)
        {
            EditorGUILayout.Space(PathGroupSpacing);
            EditorGUILayout.LabelField(title, EditorStyles.miniBoldLabel);
        }

        private static void DrawPathRow(string label, string path)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(label, GUILayout.Width(PathLabelWidth));
            EditorGUILayout.SelectableLabel(path ?? string.Empty, EditorStyles.textField,
                GUILayout.Height(EditorGUIUtility.singleLineHeight));
            EditorGUILayout.EndHorizontal();
        }
    }
}
