using System;
using System.Collections.Generic;
using UnityEngine;
using Game.Logger;

namespace Debugger
{
    public class ConsoleWindow : DebuggerWindowBase
    {
        /// <summary>日志队列最大容量，防止长时间运行内存无限增长。</summary>
        private const int MaxLogCount = 1000;

        private Queue<LogNode> _logNodes;
        private Vector2 _stackScrollPosition = Vector2.zero;
        private Vector2 _logScrollPosition = Vector2.zero;
        private int _infoCount = 0;
        private int _warningCount = 0;
        private int _errorCount = 0;
        private LogNode _selectedNode = null;

        private readonly Color32 _infoColor    = Color.white;
        private readonly Color32 _warningColor = Color.yellow;
        private readonly Color32 _errorColor   = Color.red;

        private bool _infoFilter    = true;
        private bool _warningFilter = true;
        private bool _errorFilter   = true;

        // 当前激活的 Channel 掩码（All = 全显示）
        private Channel _channelFilter = GameLogger.AllChannels;

        // Channel 过滤折叠状态
        private bool _showChannelFilter = false;
        // 堆栈详情折叠状态
        private bool _showStackDetail = true;

        // 所有已定义的 Channel 枚举值，缓存避免每帧 GC
        private static readonly Channel[] AllChannelValues =
            (Channel[])Enum.GetValues(typeof(Channel));

        /// <summary>当前是否为竖屏。</summary>
        private static bool IsPortrait => Screen.width < Screen.height;

        protected override void OnInit()
        {
            base.OnInit();
            _logNodes ??= new Queue<LogNode>();
            Application.logMessageReceived += OnLogMessageReceived;
        }

        private void OnLogMessageReceived(string logMessage, string stackTrace, LogType logType)
        {
            if (logType == LogType.Assert || logType == LogType.Exception)
                logType = LogType.Error;

            Channel channel = ParseChannelFromMessage(logMessage);
            LogNode node = LogNode.Create(logType, logMessage, stackTrace, (Channel)channel);
            _logNodes?.Enqueue(node);

            // 增量更新计数
            switch (logType)
            {
                case LogType.Log:     _infoCount++;    break;
                case LogType.Warning: _warningCount++; break;
                case LogType.Error:   _errorCount++;   break;
            }

            // 超出容量时移除最旧条目，同时修正计数
            while (_logNodes != null && _logNodes.Count > MaxLogCount)
            {
                LogNode removed = _logNodes.Dequeue();
                if (removed != null)
                {
                    switch (removed.LogType)
                    {
                        case LogType.Log:     _infoCount--;    break;
                        case LogType.Warning: _warningCount--; break;
                        case LogType.Error:   _errorCount--;   break;
                    }
                }
            }
        }

        /// <summary>
        /// 从 Logger 格式化后的消息中提取 Channel 名称。
        /// Logger 输出格式：&lt;b&gt;&lt;color=X&gt;[ChannelName] &lt;/color&gt;&lt;/b&gt; ...
        /// </summary>
        private static Channel ParseChannelFromMessage(string msg)
        {
            if (string.IsNullOrEmpty(msg)) return Channel.Default;

            int open = msg.IndexOf(">[", StringComparison.Ordinal);
            if (open < 0) return Channel.Default;

            int nameStart = open + 2;
            int nameEnd   = msg.IndexOf(']', nameStart);
            if (nameEnd < 0) return Channel.Default;

            string name = msg.Substring(nameStart, nameEnd - nameStart).Trim();
            return Enum.TryParse(name, out Channel ch) ? ch : Channel.Default;
        }

        /// <summary>
        /// 仅给时间戳前缀染色，保留消息本身的 Logger 富文本格式。
        /// 竖屏下省略帧数，节省水平空间。
        /// </summary>
        private string GetLogString(LogNode logNode)
        {
            Color32 c = GetLogStringColor(logNode.LogType);
            string timeStr = $"[{logNode.LogTime.ToLocalTime():HH:mm:ss.fff}]";

            if (IsPortrait)
            {
                // 竖屏：仅显示时间，省略帧数
                string prefix = $"<color=#{c.r:x2}{c.g:x2}{c.b:x2}{c.a:x2}>{timeStr}</color>";
                return $"{prefix} {logNode.LogMessage}";
            }

            string prefixFull = $"<color=#{c.r:x2}{c.g:x2}{c.b:x2}{c.a:x2}>" +
                                $"{timeStr}[{logNode.LogFrameCount}]</color>";
            return $"{prefixFull} {logNode.LogMessage}";
        }

        private Color32 GetLogStringColor(LogType logType)
        {
            return logType switch
            {
                LogType.Log     => _infoColor,
                LogType.Warning => _warningColor,
                LogType.Error   => _errorColor,
                _               => _infoColor,
            };
        }

        protected override void OnDispose()
        {
            base.OnDispose();
            Application.logMessageReceived -= OnLogMessageReceived;
            _logNodes?.Clear();
            _infoCount = _warningCount = _errorCount = 0;
        }

        protected override void OnDrawScrollableWindow()
        {
            // ── 第一行：清空 + 日志级别过滤 ──────────────────────────────
            DrawToolbar();

            // ── 第二行：Channel 过滤（可折叠） ───────────────────────────
            DrawChannelFilter();

            // ── 日志列表（自动撑满剩余空间） ─────────────────────────────
            GUILayout.BeginVertical("box", GUILayout.ExpandHeight(true));
            {
                _logScrollPosition = GUILayout.BeginScrollView(_logScrollPosition);
                {
                    bool selected = false;
                    foreach (LogNode logNode in _logNodes)
                    {
                        if (logNode.LogType == LogType.Log     && !_infoFilter)    continue;
                        if (logNode.LogType == LogType.Warning && !_warningFilter) continue;
                        if (logNode.LogType == LogType.Error   && !_errorFilter)   continue;

                        if ((_channelFilter & logNode.Channel) == 0) continue;

                        if (GUILayout.Toggle(_selectedNode == logNode, GetLogString(logNode)))
                        {
                            selected = true;
                            if (_selectedNode != logNode)
                            {
                                _selectedNode = logNode;
                                _stackScrollPosition = Vector2.zero;
                                _showStackDetail = true;
                            }
                        }
                    }
                    if (!selected)
                        _selectedNode = null;
                }
                GUILayout.EndScrollView();
            }
            GUILayout.EndVertical();

            // ── 堆栈详情（可折叠） ──────────────────────────────────────
            DrawStackDetail();
        }

        private void DrawToolbar()
        {
            GUILayout.BeginHorizontal();

            float clearW = IsPortrait ? 50f : 70f;
            if (GUILayout.Button("Clear", GUILayout.Width(clearW)))
            {
                _logNodes.Clear();
                _selectedNode = null;
                _infoCount = _warningCount = _errorCount = 0;
            }

            GUILayout.FlexibleSpace();

            float btnW = IsPortrait ? 52f : 90f;
            if (IsPortrait)
            {
                // 竖屏：使用简短标签
                _infoFilter    = GUILayout.Toggle(_infoFilter,    $"I({_infoCount})",     GUILayout.Width(btnW));
                _warningFilter = GUILayout.Toggle(_warningFilter, $"W({_warningCount})",  GUILayout.Width(btnW));
                _errorFilter   = GUILayout.Toggle(_errorFilter,   $"E({_errorCount})",    GUILayout.Width(btnW));
            }
            else
            {
                _infoFilter    = GUILayout.Toggle(_infoFilter,    $"Info ({_infoCount})",     GUILayout.Width(btnW));
                _warningFilter = GUILayout.Toggle(_warningFilter, $"Warning ({_warningCount})", GUILayout.Width(btnW + 10f));
                _errorFilter   = GUILayout.Toggle(_errorFilter,   $"Error ({_errorCount})",    GUILayout.Width(btnW));
            }

            GUILayout.EndHorizontal();
        }

        private void DrawChannelFilter()
        {
            // 折叠标题行
            GUILayout.BeginHorizontal();
            _showChannelFilter = GUILayout.Toggle(_showChannelFilter,
                _showChannelFilter ? "▼ Channel Filter" : "► Channel Filter",
                "button", GUILayout.ExpandWidth(true));
            GUILayout.EndHorizontal();

            if (!_showChannelFilter)
                return;

            GUILayout.BeginHorizontal();

            if (GUILayout.Button("All", GUILayout.Width(IsPortrait ? 40f : 60f)))
                _channelFilter = GameLogger.AllChannels;

            if (GUILayout.Button("None", GUILayout.Width(IsPortrait ? 50f : 60f)))
                _channelFilter = 0;

            GUILayout.EndHorizontal();

            int perRow = IsPortrait ? 3 : 7;
            float chBtnW = IsPortrait ? 56f : 80f;
            for (int i = 0; i < AllChannelValues.Length; i += perRow)
            {
                GUILayout.BeginHorizontal();
                for (int j = i; j < Mathf.Min(i + perRow, AllChannelValues.Length); j++)
                {
                    Channel ch = AllChannelValues[j];
                    bool isOn  = (_channelFilter & ch) == ch;
                    bool newOn = GUILayout.Toggle(isOn, ch.ToString(), "button", GUILayout.Width(chBtnW));
                    if (newOn != isOn)
                        _channelFilter = newOn ? (_channelFilter | ch) : (_channelFilter & ~ch);
                }
                GUILayout.EndHorizontal();
            }
        }

        private void DrawStackDetail()
        {
            if (_selectedNode == null)
                return;

            float stackH = IsPortrait ? 72f : 100f;

            GUILayout.BeginVertical("box");
            {
                // 折叠标题
                GUILayout.BeginHorizontal();
                _showStackDetail = GUILayout.Toggle(_showStackDetail,
                    _showStackDetail ? "▼ Stack" : "► Stack",
                    "button", GUILayout.Width(70f));

                // 复制按钮
                if (GUILayout.Button("Copy", GUILayout.Width(50f)))
                {
                    DebuggerClipboard.Copy(
                        $"{_selectedNode.LogMessage}{Environment.NewLine}{Environment.NewLine}{_selectedNode.StackTrack}");
                }
                GUILayout.EndHorizontal();

                if (!_showStackDetail)
                {
                    GUILayout.EndVertical();
                    return;
                }

                _stackScrollPosition = GUILayout.BeginScrollView(_stackScrollPosition, GUILayout.Height(stackH));
                {
                    Color32 c = GetLogStringColor(_selectedNode.LogType);
                    string detail = string.Format(
                        "<color=#{0:x2}{1:x2}{2:x2}{3:x2}><b>{4}</b></color>{6}{6}{5}",
                        c.r, c.g, c.b, c.a,
                        _selectedNode.LogMessage,
                        _selectedNode.StackTrack,
                        Environment.NewLine);

                    if (GUILayout.Button(detail, "label"))
                    {
                        DebuggerClipboard.Copy(
                            $"{_selectedNode.LogMessage}{Environment.NewLine}{Environment.NewLine}{_selectedNode.StackTrack}");
                    }
                }
                GUILayout.EndScrollView();
            }
            GUILayout.EndVertical();
        }
    }
}
