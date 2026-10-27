using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Game.Editor.Common;
using Game.Editor.Luban.Excel;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Luban
{
    /// <summary>
    /// Luban 配表编辑器：查看/编辑 Excel、一键打表。
    /// </summary>
    public sealed class LubanEditorWindow : GameEditorWindow
    {
        private const string WindowTitle = "Luban 配表编辑器";
        private const float LogHeight = 140f;
        private const float RefreshButtonWidth = 70f;
        private const float SaveButtonWidth = 50f;
        private const float RowButtonWidth = 50f;
        private const float DuplicateButtonWidth = 55f;
        private const float CollapseToggleWidth = 80f;
        private const float RightButtonWidth = 80f;
        private const string PrefLastPath = "Luban.TableEditor.LastPath";
        private const string PrefFileFilter = "Luban.TableEditor.FileFilter";
        private const string PrefCollapseMeta = "Luban.TableEditor.CollapseMeta";
        private const string PrefShowIssuePanel = "Luban.TableEditor.ShowIssuePanel";

        Vector2 _listScroll;
        Vector2 _logScroll;
        Vector2 _issueScroll;
        readonly List<string> _excelFiles = new List<string>();
        readonly Dictionary<string, bool> _dirtyByPath = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        int _selectedIndex = -1;
        ExcelSheetModel _sheet;
        readonly ExcelGridDrawer _grid = new ExcelGridDrawer();
        readonly ExcelEditHistory _history = new ExcelEditHistory();
        readonly List<LogLine> _logs = new List<LogLine>();
        string _status = "就绪";
        string _fileFilter = string.Empty;
        bool _busy;
        int _sheetPopupIndex;
        List<ExcelCellIssue> _issues = new List<ExcelCellIssue>();
        double _generateStartTime;
        bool _showSearchBar;
        string _searchQuery = string.Empty;
        int _searchMatchIndex = -1;
        readonly List<ExcelSearchMatch> _searchMatches = new List<ExcelSearchMatch>();
        bool _showIssuePanel = true;
        int _issueFocusIndex = -1;

        struct LogLine
        {
            public string Text;
            public bool IsError;
        }

        protected override bool HasLeftPane
        {
            get { return true; }
        }

        protected override Vector2 MinWindowSize
        {
            get { return new Vector2(960f, 600f); }
        }

        [MenuItem(LubanPathSettings.MenuRoot + "/配表编辑器", false, 100)]
        public static void Open()
        {
            var win = GetWindow<LubanEditorWindow>();
            win.titleContent = new GUIContent(WindowTitle);
            win.minSize = win.MinWindowSize;
            win.Show();
        }

        [MenuItem(LubanPathSettings.MenuRoot + "/一键打表", false, 101)]
        public static async void GenerateFromMenu()
        {
            var win = GetWindow<LubanEditorWindow>();
            win.titleContent = new GUIContent(WindowTitle);
            win.minSize = win.MinWindowSize;
            win.Show();
            await win.RunGenerateAsync();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            _fileFilter = EditorPrefs.GetString(PrefFileFilter, string.Empty);
            _showIssuePanel = EditorPrefs.GetBool(PrefShowIssuePanel, true);
            _grid.History = _history;
            _grid.OnModelChanged = OnGridModelChanged;
            _grid.OnStatus = msg => _status = msg;
            _grid.RequestDelete = RemoveSelectedRowsWithConfirm;
            RefreshFileList(restoreLast: true);
        }

        void HandleWindowHotkeys()
        {
            var evt = Event.current;
            if (evt.type != EventType.KeyDown)
                return;

            bool ctrl = evt.control || evt.command;
            if (ctrl && evt.keyCode == KeyCode.S)
            {
                SaveCurrent();
                evt.Use();
            }
            else if (ctrl && evt.keyCode == KeyCode.Z)
            {
                if (_history.Undo(_sheet))
                {
                    RefreshValidation();
                    _status = "撤销";
                    Repaint();
                }

                evt.Use();
            }
            else if (ctrl && (evt.keyCode == KeyCode.Y || (evt.shift && evt.keyCode == KeyCode.Z)))
            {
                if (_history.Redo(_sheet))
                {
                    RefreshValidation();
                    _status = "重做";
                    Repaint();
                }

                evt.Use();
            }
            else if (ctrl && evt.keyCode == KeyCode.F)
            {
                _showSearchBar = true;
                GUI.FocusControl("LubanSearchField");
                evt.Use();
            }
            else if (evt.keyCode == KeyCode.F3)
            {
                if (evt.shift)
                    MoveSearchMatch(-1);
                else
                    MoveSearchMatch(1);
                evt.Use();
            }
            else if (evt.keyCode == KeyCode.Delete)
            {
                if (GUI.GetNameOfFocusedControl() == "LubanCellEdit")
                    return;

                RemoveSelectedRowsWithConfirm();
                evt.Use();
            }
        }

        protected override void DrawToolbar()
        {
            HandleWindowHotkeys();

            bool isBusy = _busy || LubanGenerateRunner.IsRunning;
            using (new EditorGUI.DisabledScope(isBusy))
            {
                EditorToolbar.Draw(DrawToolbarLeft, DrawToolbarRight);
            }
        }

        protected override void DrawLeftPane()
        {
            EditorPane.DrawHeader("Excel 列表");
            EditorGUI.BeginChangeCheck();
            _fileFilter = EditorGUILayout.TextField(_fileFilter, EditorStyles.toolbarSearchField);
            if (EditorGUI.EndChangeCheck())
                EditorPrefs.SetString(PrefFileFilter, _fileFilter ?? string.Empty);

            using (EditorPane.BeginBox())
            {
                _listScroll = EditorGUILayout.BeginScrollView(_listScroll, GUILayout.ExpandHeight(true));
                for (int i = 0; i < _excelFiles.Count; i++)
                {
                    string path = _excelFiles[i];
                    string name = Path.GetFileName(path);
                    if (!PassFilter(name))
                        continue;

                    bool dirty = IsPathDirty(path);
                    string label = dirty ? name + " *" : name;
                    bool selected = i == _selectedIndex;
                    GUIStyle style = selected ? EditorStyles.helpBox : EditorStyles.label;

                    Rect rect = GUILayoutUtility.GetRect(0f, 22f, GUILayout.ExpandWidth(true));
                    if (Event.current.type == EventType.Repaint)
                        style.Draw(rect, new GUIContent(label), false, false, selected, false);

                    if (Event.current.type == EventType.MouseDown && rect.Contains(Event.current.mousePosition))
                    {
                        SelectFile(i);
                        Event.current.Use();
                    }
                }

                EditorGUILayout.EndScrollView();
            }
        }

        protected override void DrawContent()
        {
            if (_sheet == null)
            {
                EditorGUILayout.HelpBox("选择左侧 Excel 进行查看/编辑。\n" +
                    "方向键 / Tab / Enter 导航；F2 或 Enter 编辑；Ctrl+F 搜索。\n" +
                    "bool/枚举列支持下拉；校验问题面板可逐条跳转。\n" +
                    "修改后请先保存，再一键打表。",
                    MessageType.Info);
                return;
            }

            DrawSheetHeader();
            if (_showSearchBar)
                DrawSearchBar();
            DrawIssuePanel();
            _grid.Draw(_sheet, editable: !_busy && !LubanGenerateRunner.IsRunning);
        }

        protected override void DrawAfterBody()
        {
            DrawLogPanel();
        }

        private void DrawToolbarLeft()
        {
            if (EditorToolbar.Button("刷新列表", RefreshButtonWidth))
                RefreshFileList(restoreLast: false);

            if (EditorToolbar.Button("保存", SaveButtonWidth))
                SaveCurrent();

            if (EditorToolbar.Button("增行", RowButtonWidth))
                AddRow();

            if (EditorToolbar.Button("删行", RowButtonWidth))
                RemoveSelectedRowsWithConfirm();

            if (EditorToolbar.Button("复制行", DuplicateButtonWidth))
                DuplicateRow();

            EditorToolbar.Space();

            bool collapse = _sheet == null || _sheet.CollapseMetaRows;
            bool newCollapse = EditorToolbar.Toggle(collapse, "折叠元数据", CollapseToggleWidth);
            if (_sheet != null && newCollapse != _sheet.CollapseMetaRows)
            {
                _sheet.CollapseMetaRows = newCollapse;
                EditorPrefs.SetBool(PrefCollapseMeta, newCollapse);
                _grid.ResetScroll();
            }
        }

        private void DrawToolbarRight()
        {
            if (EditorToolbar.Button("打开 Excel", RightButtonWidth))
                OpenCurrentInExcel();

            if (EditorToolbar.Button("打开 Data", RightButtonWidth))
                EditorUtility.RevealInFinder(LubanPathSettings.DatasDir);

            if (EditorToolbar.Button("一键打表", RightButtonWidth))
                _ = RunGenerateAsync();
        }

        void DrawSheetHeader()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                string title = Path.GetFileName(_sheet.FilePath);
                if (_sheet.IsDirty)
                    title += " *";
                EditorGUILayout.LabelField(title, EditorStyles.boldLabel, GUILayout.MinWidth(120f));

                if (_sheet.AvailableSheetNames.Count > 1)
                {
                    EditorGUILayout.LabelField("工作表", GUILayout.Width(40f));
                    int newIndex = EditorGUILayout.Popup(_sheetPopupIndex, _sheet.AvailableSheetNames.ToArray(),
                        GUILayout.Width(160f));
                    if (newIndex != _sheetPopupIndex)
                        SwitchSheet(newIndex);
                }
                else
                {
                    EditorGUILayout.LabelField($"工作表: {_sheet.SheetName}", EditorStyles.miniLabel);
                }

                GUILayout.FlexibleSpace();
                if (GUILayout.Button("搜索", EditorStyles.miniButton, GUILayout.Width(50)))
                    _showSearchBar = !_showSearchBar;
            }
        }

        void DrawSearchBar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                EditorGUILayout.LabelField("查找", GUILayout.Width(30f));
                GUI.SetNextControlName("LubanSearchField");
                EditorGUI.BeginChangeCheck();
                _searchQuery = EditorGUILayout.TextField(_searchQuery, GUILayout.MinWidth(160f));
                if (EditorGUI.EndChangeCheck())
                    RefreshSearchMatches(resetIndex: true);

                using (new EditorGUI.DisabledScope(_searchMatches.Count == 0))
                {
                    if (GUILayout.Button("上一个", EditorStyles.toolbarButton, GUILayout.Width(50)))
                        MoveSearchMatch(-1);
                    if (GUILayout.Button("下一个", EditorStyles.toolbarButton, GUILayout.Width(50)))
                        MoveSearchMatch(1);
                }

                string countText = _searchMatches.Count == 0
                    ? "0/0"
                    : $"{_searchMatchIndex + 1}/{_searchMatches.Count}";
                EditorGUILayout.LabelField(countText, EditorStyles.miniLabel, GUILayout.Width(48f));

                if (GUILayout.Button("×", EditorStyles.toolbarButton, GUILayout.Width(22f)))
                {
                    _showSearchBar = false;
                    _searchMatches.Clear();
                    _searchMatchIndex = -1;
                    _grid.SetSearchHits(null);
                }
            }
        }

        void DrawIssuePanel()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                bool show = EditorGUILayout.Foldout(_showIssuePanel, $"校验问题 ({_issues.Count})", true);
                if (show != _showIssuePanel)
                {
                    _showIssuePanel = show;
                    EditorPrefs.SetBool(PrefShowIssuePanel, show);
                }

                if (_issues.Count > 0)
                {
                    GUILayout.FlexibleSpace();
                    using (new EditorGUI.DisabledScope(_issueFocusIndex <= 0))
                    {
                        if (GUILayout.Button("上一条", EditorStyles.miniButton, GUILayout.Width(50)))
                            JumpToIssue(_issueFocusIndex - 1);
                    }

                    using (new EditorGUI.DisabledScope(_issueFocusIndex < 0 || _issueFocusIndex >= _issues.Count - 1))
                    {
                        if (GUILayout.Button("下一条", EditorStyles.miniButton, GUILayout.Width(50)))
                            JumpToIssue(_issueFocusIndex + 1);
                    }
                }
            }

            if (!_showIssuePanel || _issues.Count == 0)
                return;

            _issueScroll = EditorGUILayout.BeginScrollView(_issueScroll, GUILayout.Height(Math.Min(120f,
                24f * _issues.Count + 8f)));
            for (int i = 0; i < _issues.Count; i++)
            {
                var issue = _issues[i];
                string colName = _sheet.GetFieldName(issue.Col);
                string label = $"行 {issue.Row + 1}  列 {colName}  —  {issue.Message}";
                bool focused = i == _issueFocusIndex;
                var style = focused ? EditorStyles.boldLabel : EditorStyles.miniLabel;

                Rect rect = GUILayoutUtility.GetRect(0f, 18f, GUILayout.ExpandWidth(true));
                if (Event.current.type == EventType.Repaint && focused)
                    EditorGUI.DrawRect(rect, new Color(0.3f, 0.5f, 0.9f, 0.15f));

                if (GUI.Button(rect, label, style))
                    JumpToIssue(i);
            }

            EditorGUILayout.EndScrollView();
        }

        void DrawLogPanel()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorPane.DrawHeader("日志");
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("复制日志", EditorStyles.miniButton, GUILayout.Width(70)))
                    CopyLogs();
                if (GUILayout.Button("清空", EditorStyles.miniButton, GUILayout.Width(50)))
                    _logs.Clear();
            }

            using (EditorPane.BeginBox(expandHeight: false))
            {
                _logScroll = EditorGUILayout.BeginScrollView(_logScroll, GUILayout.Height(LogHeight));
                foreach (var line in _logs)
                {
                    GUIStyle style = line.IsError ? EditorStyles.boldLabel : EditorStyles.miniLabel;
                    Color old = GUI.contentColor;
                    if (line.IsError)
                        GUI.contentColor = new Color(1f, 0.45f, 0.4f);

                    Rect rect = GUILayoutUtility.GetRect(0f, 16f, GUILayout.ExpandWidth(true));
                    if (GUI.Button(rect, line.Text, style))
                        TryJumpFromLog(line.Text);

                    GUI.contentColor = old;
                }

                EditorGUILayout.EndScrollView();
            }
        }

        protected override void DrawStatusBar()
        {
            RefreshWindowTitle();

            string status = _status;
            if (_busy || LubanGenerateRunner.IsRunning)
            {
                double elapsed = EditorApplication.timeSinceStartup - _generateStartTime;
                status = $"打表中 {elapsed:0.0}s";
            }

            string extra = null;
            if (_sheet != null)
            {
                extra = $"行 {_sheet.Rows.Count}（数据 {_sheet.CountDataRows()}）  列 {_sheet.ColumnCount}";
                if (_history.CanUndo)
                    extra += "  Undo";
            }

            EditorStatusBar.Draw(status, isDirty: _sheet != null && _sheet.IsDirty, errorCount: _issues.Count,
                extra: extra);
        }

        private void RefreshWindowTitle()
        {
            string title = WindowTitle;
            if (_sheet != null && _sheet.IsDirty)
                title += " *";

            if (titleContent == null || titleContent.text != title)
                titleContent = new GUIContent(title);
        }

        bool PassFilter(string fileName)
        {
            if (string.IsNullOrWhiteSpace(_fileFilter))
                return true;
            return fileName.IndexOf(_fileFilter.Trim(), StringComparison.OrdinalIgnoreCase) >= 0;
        }

        bool IsPathDirty(string path)
        {
            if (_sheet != null
                && string.Equals(_sheet.FilePath, path, StringComparison.OrdinalIgnoreCase)
                && _sheet.IsDirty)
            {
                return true;
            }

            return _dirtyByPath.TryGetValue(path, out bool dirty) && dirty;
        }

        void RefreshFileList(bool restoreLast)
        {
            _excelFiles.Clear();
            _excelFiles.AddRange(ExcelWorkbookService.ListExcelFiles(LubanPathSettings.DatasDir));
            if (_selectedIndex >= _excelFiles.Count)
            {
                _selectedIndex = -1;
                _sheet = null;
            }

            AppendLog($"扫描到 {_excelFiles.Count} 个 Excel：{LubanPathSettings.DatasDir}");

            if (restoreLast)
            {
                string last = EditorPrefs.GetString(PrefLastPath, string.Empty);
                if (!string.IsNullOrEmpty(last))
                {
                    int idx = _excelFiles.FindIndex(p =>
                        string.Equals(p, last, StringComparison.OrdinalIgnoreCase));
                    if (idx >= 0)
                        SelectFile(idx, skipDirtyPrompt: true);
                }
            }

            Repaint();
        }

        void SelectFile(int index, bool skipDirtyPrompt = false)
        {
            if (index < 0 || index >= _excelFiles.Count)
                return;

            if (!skipDirtyPrompt && _sheet != null && _sheet.IsDirty)
            {
                int choice = EditorUtility.DisplayDialogComplex("未保存的修改",
                    $"表格 {Path.GetFileName(_sheet.FilePath)} 有未保存修改，是否保存？", "保存", "取消", "不保存");
                if (choice == 0)
                {
                    if (!SaveCurrent())
                        return;
                }
                else if (choice == 1)
                {
                    return;
                }
                else
                {
                    _dirtyByPath[_sheet.FilePath] = false;
                }
            }

            _selectedIndex = index;
            LoadSelected();
        }

        void LoadSelected(string preferredSheet = null)
        {
            if (_selectedIndex < 0 || _selectedIndex >= _excelFiles.Count)
                return;

            string path = _excelFiles[_selectedIndex];
            try
            {
                _sheet = ExcelWorkbookService.Load(path, preferredSheet);
                _sheet.CollapseMetaRows = EditorPrefs.GetBool(PrefCollapseMeta, true);
                _sheetPopupIndex = Math.Max(0, _sheet.AvailableSheetNames.FindIndex(n =>
                    string.Equals(n, _sheet.SheetName, StringComparison.OrdinalIgnoreCase)));
                _history.Clear();
                _grid.ResetScroll();
                _grid.ClearSelection();
                RefreshValidation();
                SelectFirstDataCell();
                ClearSearch();
                EditorPrefs.SetString(PrefLastPath, path);
                _status = $"已加载 {Path.GetFileName(path)}";
                AppendLog(_status);
            }
            catch (Exception ex)
            {
                _sheet = null;
                _status = "加载失败";
                AppendLog("加载失败：" + ex.Message, isError: true);
                EditorUtility.DisplayDialog("加载失败", ex.Message, "确定");
            }

            Repaint();
        }

        void SwitchSheet(int newIndex)
        {
            if (_sheet == null || newIndex < 0 || newIndex >= _sheet.AvailableSheetNames.Count)
                return;

            if (_sheet.IsDirty)
            {
                int choice = EditorUtility.DisplayDialogComplex("未保存的修改", "切换 Sheet 前是否保存当前表？", "保存", "取消",
                    "不保存");
                if (choice == 0)
                {
                    if (!SaveCurrent())
                        return;
                }
                else if (choice == 1)
                {
                    return;
                }
            }

            string name = _sheet.AvailableSheetNames[newIndex];
            _sheetPopupIndex = newIndex;
            LoadSelected(name);
        }

        bool SaveCurrent()
        {
            if (_sheet == null)
            {
                AppendLog("没有可保存的表格。");
                return false;
            }

            RefreshValidation();
            if (_issues.Count > 0)
            {
                bool cont = EditorUtility.DisplayDialog("存在校验问题", $"当前表有 {_issues.Count} 个校验问题，仍要保存吗？",
                    "仍要保存", "取消");
                if (!cont)
                    return false;
            }

            try
            {
                ExcelWorkbookService.Save(_sheet);
                _dirtyByPath[_sheet.FilePath] = false;
                _status = $"已保存 {Path.GetFileName(_sheet.FilePath)}";
                AppendLog(_status);
                return true;
            }
            catch (Exception ex)
            {
                AppendLog("保存失败：" + ex.Message, isError: true);
                EditorUtility.DisplayDialog("保存失败", ex.Message, "确定");
                return false;
            }
        }

        void AddRow()
        {
            if (_sheet == null)
                return;

            int insertAt = _grid.SelectedRow >= 0 ? _grid.SelectedRow + 1 : -1;
            if (insertAt >= 0 && insertAt < _sheet.Rows.Count && _sheet.Rows[insertAt].IsMeta)
                insertAt = -1;

            var row = _sheet.AddDataRow(insertAt);
            int actual = _sheet.Rows.IndexOf(row);
            _history.RecordRowInsert(actual, row);
            OnGridModelChanged();
            _status = "已新增数据行";
            Repaint();
        }

        void DuplicateRow()
        {
            if (_sheet == null)
                return;
            int row = _grid.SelectedRow;
            if (row < 0)
            {
                EditorUtility.DisplayDialog("复制行", "请先选中数据行。", "确定");
                return;
            }

            var copy = _sheet.DuplicateRow(row);
            if (copy == null)
            {
                EditorUtility.DisplayDialog("复制行", "元数据行不可复制。", "确定");
                return;
            }

            int actual = _sheet.Rows.IndexOf(copy);
            _history.RecordRowInsert(actual, copy);
            OnGridModelChanged();
            _status = "已复制行";
            Repaint();
        }

        void RemoveSelectedRowsWithConfirm()
        {
            if (_sheet == null)
                return;

            var selected = _grid.SelectedRows.OrderByDescending(i => i).ToList();
            if (selected.Count == 0)
            {
                EditorUtility.DisplayDialog("删行", "请先点击左侧行号选中数据行。", "确定");
                return;
            }

            int removable = selected.Count(i => i >= 0 && i < _sheet.Rows.Count && !_sheet.Rows[i].IsMeta);
            if (removable <= 0)
            {
                EditorUtility.DisplayDialog("删行", "元数据行不可删除。", "确定");
                return;
            }

            if (!EditorUtility.DisplayDialog("删行确认", $"确定删除 {removable} 行数据吗？", "删除", "取消"))
                return;

            foreach (int row in selected)
            {
                if (row < 0 || row >= _sheet.Rows.Count || _sheet.Rows[row].IsMeta)
                    continue;
                var snapshot = _sheet.Rows[row].Clone();
                if (_sheet.RemoveRow(row))
                    _history.RecordRowRemove(row, snapshot);
            }

            _grid.ClearSelection();
            OnGridModelChanged();
            _status = "已删除数据行";
            Repaint();
        }

        void OpenCurrentInExcel()
        {
            string path = _sheet?.FilePath;
            if (string.IsNullOrEmpty(path) && _selectedIndex >= 0 && _selectedIndex < _excelFiles.Count)
                path = _excelFiles[_selectedIndex];
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                EditorUtility.DisplayDialog("打开 Excel", "没有可打开的文件。", "确定");
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = path,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                AppendLog("打开 Excel 失败：" + ex.Message, isError: true);
            }
        }

        void OnGridModelChanged()
        {
            if (_sheet != null)
                _dirtyByPath[_sheet.FilePath] = _sheet.IsDirty;
            RefreshValidation();
            Repaint();
        }

        void RefreshValidation()
        {
            _issues = _sheet == null ? new List<ExcelCellIssue>() : ExcelSheetValidator.ValidateAll(_sheet);
            _grid.SetIssues(_issues);
            if (_issueFocusIndex >= _issues.Count)
                _issueFocusIndex = _issues.Count > 0 ? 0 : -1;
        }

        void JumpToIssue(int index)
        {
            if (_issues == null || _issues.Count == 0)
                return;
            index = Mathf.Clamp(index, 0, _issues.Count - 1);
            _issueFocusIndex = index;
            var issue = _issues[index];
            _grid.JumpToCell(issue.Row, issue.Col);
            _status = issue.Message;
            Repaint();
        }

        void SelectFirstDataCell()
        {
            if (_sheet == null)
                return;
            for (int r = 0; r < _sheet.Rows.Count; r++)
            {
                if (_sheet.Rows[r].IsMeta)
                    continue;
                _grid.SelectCell(r, 0);
                return;
            }
        }

        void RefreshSearchMatches(bool resetIndex)
        {
            _searchMatches.Clear();
            if (_sheet == null || string.IsNullOrWhiteSpace(_searchQuery))
            {
                _searchMatchIndex = -1;
                _grid.SetSearchHits(null);
                return;
            }

            _searchMatches.AddRange(ExcelSheetSearcher.FindAll(_sheet, _searchQuery.Trim()));
            var hits = new List<(int row, int col)>(_searchMatches.Count);
            foreach (var match in _searchMatches)
                hits.Add((match.Row, match.Col));
            _grid.SetSearchHits(hits);

            if (_searchMatches.Count == 0)
            {
                _searchMatchIndex = -1;
                _status = "未找到匹配";
                return;
            }

            if (resetIndex || _searchMatchIndex < 0 || _searchMatchIndex >= _searchMatches.Count)
                _searchMatchIndex = 0;

            JumpToSearchMatch(_searchMatchIndex);
        }

        void MoveSearchMatch(int delta)
        {
            if (_sheet == null)
                return;

            if (_searchMatches.Count == 0)
                RefreshSearchMatches(resetIndex: true);
            if (_searchMatches.Count == 0)
                return;

            _searchMatchIndex = (_searchMatchIndex + delta) % _searchMatches.Count;
            if (_searchMatchIndex < 0)
                _searchMatchIndex += _searchMatches.Count;

            JumpToSearchMatch(_searchMatchIndex);
        }

        void JumpToSearchMatch(int index)
        {
            if (index < 0 || index >= _searchMatches.Count)
                return;

            var match = _searchMatches[index];
            _grid.JumpToCell(match.Row, match.Col);
            _status = $"搜索 {_searchMatchIndex + 1}/{_searchMatches.Count}：{match.Value}";
            Repaint();
        }

        void ClearSearch()
        {
            _searchQuery = string.Empty;
            _searchMatches.Clear();
            _searchMatchIndex = -1;
            _grid.SetSearchHits(null);
        }

        void TryJumpFromLog(string line)
        {
            if (!ExcelSheetValidator.TryParseGenerateError(line, out string fileHint, out int row, out int col))
                return;

            if (!string.IsNullOrEmpty(fileHint))
            {
                int idx = _excelFiles.FindIndex(p =>
                    string.Equals(Path.GetFileName(p), fileHint, StringComparison.OrdinalIgnoreCase));
                if (idx >= 0 && idx != _selectedIndex)
                    SelectFile(idx);
            }

            if (_sheet != null && row >= 0)
            {
                _grid.JumpToCell(row, Math.Max(0, col));
                _status = $"跳转到行 {row + 1}" + (col >= 0 ? $" 列 {col + 1}" : string.Empty);
                Repaint();
            }
        }

        void CopyLogs()
        {
            var sb = new StringBuilder();
            foreach (var line in _logs)
                sb.AppendLine(line.Text);
            EditorGUIUtility.systemCopyBuffer = sb.ToString();
            _status = "日志已复制";
        }

        public async System.Threading.Tasks.Task RunGenerateAsync()
        {
            if (_busy || LubanGenerateRunner.IsRunning)
                return;

            if (_sheet != null && _sheet.IsDirty)
            {
                if (EditorUtility.DisplayDialog("未保存的修改", "当前表有未保存修改，打表前是否保存？", "保存并打表", "取消"))
                {
                    if (!SaveCurrent())
                        return;
                }
                else
                {
                    return;
                }
            }

            if (_sheet != null)
            {
                RefreshValidation();
                if (_issues.Count > 0)
                {
                    bool cont = EditorUtility.DisplayDialog("校验未通过", $"当前表有 {_issues.Count} 个问题，仍要打表吗？",
                        "仍要打表", "取消并定位");
                    if (!cont)
                    {
                        JumpToIssue(0);
                        return;
                    }
                }
            }

            _busy = true;
            _generateStartTime = EditorApplication.timeSinceStartup;
            _status = "打表中...";
            AppendLog("======== 开始打表 ========");
            Repaint();

            try
            {
                var result = await LubanGenerateRunner.RunAsync(line =>
                {
                    bool isError = !string.IsNullOrEmpty(line)
                                   && (line.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0
                                       || line.IndexOf("exception", StringComparison.OrdinalIgnoreCase) >= 0
                                       || line.IndexOf("失败", StringComparison.OrdinalIgnoreCase) >= 0);
                    AppendLog(line, isError);
                });

                if (result.Success)
                {
                    _status = "打表成功";
                    AppendLog("======== 打表成功 ========");
                }
                else
                {
                    _status = "打表失败";
                    AppendLog("======== 打表失败 ========", isError: true);
                    if (!string.IsNullOrEmpty(result.Error))
                        AppendLog(result.Error, isError: true);
                    EditorUtility.DisplayDialog("打表失败", string.IsNullOrEmpty(result.Error)
                        ? $"退出码 {result.ExitCode}，请查看日志。"
                        : result.Error, "确定");
                }
            }
            finally
            {
                _busy = false;
                Repaint();
            }
        }

        void AppendLog(string line, bool isError = false)
        {
            if (string.IsNullOrEmpty(line))
                return;

            string stamped = $"[{DateTime.Now:HH:mm:ss}] {line}";
            bool error = isError || line.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0;
            EditorApplication.delayCall += () =>
            {
                _logs.Add(new LogLine { Text = stamped, IsError = error });
                if (_logs.Count > 500)
                    _logs.RemoveRange(0, _logs.Count - 500);
                _logScroll.y = float.MaxValue;
                Repaint();
            };
        }

        void OnDestroy()
        {
            if (_sheet != null && _sheet.IsDirty)
            {
                if (EditorUtility.DisplayDialog("未保存的修改", $"表格 {Path.GetFileName(_sheet.FilePath)} 有未保存修改，是否保存？", "保存",
                    "不保存"))
                {
                    SaveCurrent();
                }
            }
        }
    }
}
