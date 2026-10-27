using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Luban.Excel
{
    /// <summary>
    /// Excel 网格：字段列头、列宽、双击编辑、多选与右键菜单。
    /// </summary>
    public sealed class ExcelGridDrawer
    {
        const float RowHeaderWidth = 48f;
        const float DefaultColWidth = 120f;
        const float MinColWidth = 48f;
        const float MaxColWidth = 480f;
        const float RowHeight = 22f;
        const float ResizeHandleWidth = 4f;
        const string PrefColWidthPrefix = "Luban.TableEditor.ColWidth.";

        Vector2 _scroll;
        readonly HashSet<int> _selectedRows = new HashSet<int>();
        int _anchorRow = -1;
        int _selectedCol = -1;
        int _editingRow = -1;
        int _editingCol = -1;
        string _editingValue = string.Empty;
        float[] _colWidths;
        int _resizingCol = -1;
        float _resizeStartX;
        float _resizeStartWidth;
        int _focusRow = -1;
        int _focusCol = -1;
        readonly HashSet<(int row, int col)> _searchHits = new HashSet<(int, int)>();
        readonly Dictionary<(int row, int col), string> _issueMap = new Dictionary<(int, int), string>();
        List<int> _lastVisibleRows = new List<int>();

        static GUIStyle _metaStyle;
        static GUIStyle _headerStyle;
        static GUIStyle _errorStyle;
        static GUIStyle _fieldHeaderStyle;
        static GUIStyle _cellStyle;
        static GUIStyle _editStyle;
        static GUIStyle _rowHeaderStyle;
        static GUIStyle _popupStyle;

        public ExcelEditHistory History { get; set; }
        public Action OnModelChanged { get; set; }
        public Action<string> OnStatus { get; set; }
        public Action RequestDelete { get; set; }

        public void ResetScroll()
        {
            _scroll = Vector2.zero;
        }

        public int SelectedRow
        {
            get
            {
                if (_selectedRows.Count == 0)
                    return -1;
                int min = int.MaxValue;
                foreach (int r in _selectedRows)
                {
                    if (r < min)
                        min = r;
                }

                return min;
            }
        }

        public IReadOnlyCollection<int> SelectedRows
        {
            get
            {
                return _selectedRows;
            }
        }

        public int SelectedCol
        {
            get
            {
                return _selectedCol;
            }
        }

        public int ActiveRow
        {
            get
            {
                return _editingRow >= 0 ? _editingRow : SelectedRow;
            }
        }

        public int ActiveCol
        {
            get
            {
                return _editingCol >= 0 ? _editingCol : _selectedCol;
            }
        }

        public void SelectCell(int row, int col, bool scrollIntoView = true)
        {
            CommitEdit(null, true);
            _selectedRows.Clear();
            if (row >= 0)
            {
                _selectedRows.Add(row);
                _anchorRow = row;
            }

            _selectedCol = col;
            _focusRow = row;
            _focusCol = col;

            if (scrollIntoView)
                ScrollCellIntoView(row, col);
        }

        public void SetSearchHits(IEnumerable<(int row, int col)> hits)
        {
            _searchHits.Clear();
            if (hits == null)
                return;
            foreach (var hit in hits)
                _searchHits.Add(hit);
        }

        public bool TryHandleNavigationKey(ExcelSheetModel model, bool editable, Event evt)
        {
            if (model == null || evt == null || evt.type != EventType.KeyDown)
                return false;

            string focused = GUI.GetNameOfFocusedControl();
            if (focused == "LubanSearchField")
                return false;

            if (_editingRow >= 0)
            {
                if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
                {
                    CommitEdit(model, true);
                    TryMoveCell(model, 1, 0);
                    evt.Use();
                    return true;
                }

                if (evt.keyCode == KeyCode.Tab)
                {
                    CommitEdit(model, true);
                    TryMoveCell(model, 0, evt.shift ? -1 : 1);
                    evt.Use();
                    return true;
                }

                return false;
            }

            switch (evt.keyCode)
            {
                case KeyCode.UpArrow:
                    TryMoveCell(model, -1, 0);
                    evt.Use();
                    return true;
                case KeyCode.DownArrow:
                    TryMoveCell(model, 1, 0);
                    evt.Use();
                    return true;
                case KeyCode.LeftArrow:
                    TryMoveCell(model, 0, -1);
                    evt.Use();
                    return true;
                case KeyCode.RightArrow:
                    TryMoveCell(model, 0, 1);
                    evt.Use();
                    return true;
                case KeyCode.Tab:
                    TryMoveCell(model, 0, evt.shift ? -1 : 1);
                    evt.Use();
                    return true;
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    if (editable && TryBeginEditActiveCell(model))
                    {
                        evt.Use();
                        return true;
                    }

                    TryMoveCell(model, 1, 0);
                    evt.Use();
                    return true;
                case KeyCode.F2:
                    if (editable && TryBeginEditActiveCell(model))
                    {
                        evt.Use();
                        return true;
                    }

                    return false;
                default:
                    return false;
            }
        }

        public bool TryBeginEditActiveCell(ExcelSheetModel model)
        {
            int row = ActiveRow;
            int col = ActiveCol;
            if (row < 0 || col < 0 || row >= model.Rows.Count || col >= model.ColumnCount)
                return false;
            if (model.Rows[row].IsMeta)
                return false;
            if (ExcelColumnEditHint.TryGetDropdownOptions(model, col, out _))
                return false;

            string value = col < model.Rows[row].Cells.Count ? model.Rows[row].Cells[col] : string.Empty;
            BeginEdit(model, row, col, value);
            return true;
        }

        public void Draw(ExcelSheetModel model, bool editable)
        {
            EnsureStyles();
            if (model == null)
            {
                EditorGUILayout.HelpBox("未加载表格。", MessageType.Info);
                return;
            }

            if (model.ColumnCount <= 0 || model.Rows.Count == 0)
            {
                EditorGUILayout.HelpBox("表格为空。", MessageType.Info);
                return;
            }

            EnsureColumnWidths(model);
            if (TryHandleNavigationKey(model, editable, Event.current))
            { }
            else
                HandleClipboardKeyboard(model, editable);

            _lastVisibleRows = BuildVisibleRowIndices(model);

            float contentWidth = RowHeaderWidth + SumColumnWidths(0, model.ColumnCount);
            float contentHeight = Math.Max(RowHeight, (_lastVisibleRows.Count + 1) * RowHeight);

            _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.ExpandHeight(true));
            Rect viewRect = GUILayoutUtility.GetRect(contentWidth, contentHeight);
            DrawGridContent(viewRect, model, _lastVisibleRows, editable);
            EditorGUILayout.EndScrollView();

            HandleColumnResize(model);
            HandleContextMenu(model, editable);
        }

        void DrawGridContent(Rect viewRect, ExcelSheetModel model, List<int> visibleRows, bool editable)
        {
            if (visibleRows.Count == 0)
            {
                EditorGUI.LabelField(viewRect, "没有可显示的数据行。", EditorStyles.centeredGreyMiniLabel);
                return;
            }

            DrawHeaderRow(viewRect, model);

            float rowStartY = viewRect.y + RowHeight;
            for (int vi = 0; vi < visibleRows.Count; vi++)
            {
                int r = visibleRows[vi];
                float y = rowStartY + vi * RowHeight;
                DrawDataRow(viewRect.x, y, model, r, model.Rows[r], editable);
            }

            if (_focusRow >= 0)
                _focusRow = -1;
        }

        void DrawHeaderRow(Rect viewRect, ExcelSheetModel model)
        {
            var corner = new Rect(viewRect.x, viewRect.y, RowHeaderWidth, RowHeight);
            GUI.Box(corner, "#", _headerStyle);

            float x = viewRect.x + RowHeaderWidth;
            for (int c = 0; c < model.ColumnCount; c++)
            {
                float w = GetColWidth(c);
                var rect = new Rect(x, viewRect.y, w, RowHeight);
                string title = model.GetFieldName(c);
                GUI.Box(rect, new GUIContent(title, BuildColumnTooltip(model, c)), _fieldHeaderStyle);

                var handle = new Rect(rect.xMax - ResizeHandleWidth, rect.y, ResizeHandleWidth * 2f, rect.height);
                EditorGUIUtility.AddCursorRect(handle, MouseCursor.ResizeHorizontal);
                if (Event.current.type == EventType.MouseDown && Event.current.button == 0
                    && handle.Contains(Event.current.mousePosition))
                {
                    _resizingCol = c;
                    _resizeStartX = Event.current.mousePosition.x;
                    _resizeStartWidth = w;
                    Event.current.Use();
                }

                x += w;
            }
        }

        void DrawDataRow(float originX, float y, ExcelSheetModel model, int r, ExcelRowModel row, bool editable)
        {
            var headerRect = new Rect(originX, y, RowHeaderWidth, RowHeight);
            Color old = GUI.backgroundColor;
            if (_selectedRows.Contains(r))
                GUI.backgroundColor = new Color(0.4f, 0.65f, 1f, 1f);
            if (_focusRow == r)
                GUI.backgroundColor = new Color(1f, 0.7f, 0.2f, 1f);
            if (GUI.Button(headerRect, (r + 1).ToString(), _rowHeaderStyle))
            {
                SelectCell(r, Math.Max(0, _selectedCol), scrollIntoView: false);
                SelectRow(r, Event.current);
            }

            GUI.backgroundColor = old;

            float x = originX + RowHeaderWidth;
            for (int c = 0; c < model.ColumnCount; c++)
            {
                float w = GetColWidth(c);
                DrawCell(model, r, c, row, new Rect(x, y, w, RowHeight), editable);
                x += w;
            }
        }

        List<int> BuildVisibleRowIndices(ExcelSheetModel model)
        {
            var list = new List<int>(model.Rows.Count);
            for (int r = 0; r < model.Rows.Count; r++)
            {
                if (model.CollapseMetaRows && model.Rows[r].IsMeta)
                    continue;
                list.Add(r);
            }

            return list;
        }

        public void ClearSelection()
        {
            _selectedRows.Clear();
            _anchorRow = -1;
            _selectedCol = -1;
            _searchHits.Clear();
            CommitEdit(null, false);
            _editingRow = -1;
            _editingCol = -1;
        }

        public void SetIssues(IEnumerable<ExcelCellIssue> issues)
        {
            _issueMap.Clear();
            if (issues == null)
                return;
            foreach (var issue in issues)
                _issueMap[(issue.Row, issue.Col)] = issue.Message;
        }

        public void JumpToCell(int row, int col)
        {
            SelectCell(row, col, scrollIntoView: false);
            ScrollCellIntoView(row, col);
        }

        void ScrollCellIntoView(int row, int col)
        {
            int visibleIndex = _lastVisibleRows != null ? _lastVisibleRows.IndexOf(row) : -1;
            if (visibleIndex < 0)
                visibleIndex = Math.Max(0, row);
            _scroll.y = Math.Max(0f, visibleIndex * RowHeight - 80f);

            if (col >= 0 && _colWidths != null)
            {
                float x = RowHeaderWidth;
                for (int i = 0; i < col && i < _colWidths.Length; i++)
                    x += _colWidths[i];
                _scroll.x = Math.Max(0f, x - 80f);
            }
        }

        public bool TryCopySelection(ExcelSheetModel model)
        {
            if (model == null || _selectedRows.Count == 0)
                return false;

            var rows = new List<int>(_selectedRows);
            rows.Sort();
            var sb = new StringBuilder();
            for (int i = 0; i < rows.Count; i++)
            {
                int r = rows[i];
                if (r < 0 || r >= model.Rows.Count)
                    continue;
                var row = model.Rows[r];
                for (int c = 0; c < model.ColumnCount; c++)
                {
                    if (c > 0)
                        sb.Append('\t');
                    sb.Append(c < row.Cells.Count ? row.Cells[c] : string.Empty);
                }

                if (i < rows.Count - 1)
                    sb.AppendLine();
            }

            EditorGUIUtility.systemCopyBuffer = sb.ToString();
            OnStatus?.Invoke($"已复制 {rows.Count} 行");
            return true;
        }

        public bool TryPaste(ExcelSheetModel model, bool editable)
        {
            if (!editable || model == null)
                return false;

            int startRow = SelectedRow;
            if (startRow < 0)
                startRow = model.Rows.Count > 0 ? model.Rows.Count - 1 : 0;
            if (startRow < 0 || startRow >= model.Rows.Count || model.Rows[startRow].IsMeta)
                return false;

            string clip = EditorGUIUtility.systemCopyBuffer ?? string.Empty;
            if (string.IsNullOrEmpty(clip))
                return false;

            string[] lines = clip.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            int row = startRow;
            int startCol = Math.Max(0, _selectedCol);

            for (int li = 0; li < lines.Length; li++)
            {
                if (string.IsNullOrEmpty(lines[li]) && li == lines.Length - 1)
                    break;

                while (row < model.Rows.Count && model.Rows[row].IsMeta)
                    row++;
                if (row >= model.Rows.Count)
                {
                    var added = model.AddDataRow();
                    History?.RecordRowInsert(model.Rows.Count - 1, added);
                    row = model.Rows.Count - 1;
                }

                string[] cells = lines[li].Split('\t');
                var target = model.Rows[row];
                target.EnsureColumnCount(model.ColumnCount);
                for (int c = 0; c < cells.Length; c++)
                {
                    int col = startCol + c;
                    if (col >= model.ColumnCount)
                        break;
                    string oldValue = target.Cells[col];
                    string newValue = cells[c] ?? string.Empty;
                    if (string.Equals(oldValue, newValue, StringComparison.Ordinal))
                        continue;
                    History?.RecordCellChange(row, col, oldValue, newValue);
                    target.Cells[col] = newValue;
                    model.IsDirty = true;
                }

                row++;
            }

            OnModelChanged?.Invoke();
            OnStatus?.Invoke("已粘贴");
            return true;
        }

        void DrawCell(ExcelSheetModel model, int r, int c, ExcelRowModel row, Rect cellRect, bool editable)
        {
            string value = c < row.Cells.Count ? row.Cells[c] : string.Empty;
            bool hasIssue = _issueMap.TryGetValue((r, c), out string issueMsg);
            bool isSearchHit = _searchHits.Contains((r, c));
            bool isActive = ActiveRow == r && ActiveCol == c;
            bool isEditing = editable && !row.IsMeta && _editingRow == r && _editingCol == c;

            if (row.IsMeta || !editable)
            {
                EditorGUI.LabelField(cellRect, value, _metaStyle);
                return;
            }

            if (isSearchHit)
                EditorGUI.DrawRect(cellRect, new Color(1f, 0.95f, 0.4f, 0.35f));
            if (hasIssue)
                EditorGUI.DrawRect(cellRect, new Color(0.75f, 0.2f, 0.2f, 0.25f));
            if (isActive && !isEditing)
                DrawActiveCellBorder(cellRect);

            if (ExcelColumnEditHint.TryGetDropdownOptions(model, c, out string[] options))
            {
                DrawDropdownCell(model, r, c, row, cellRect, value, options);
                return;
            }

            if (isEditing)
            {
                GUI.SetNextControlName("LubanCellEdit");
                string newValue = EditorGUI.TextField(cellRect, _editingValue, _editStyle);
                if (!string.Equals(newValue, _editingValue, StringComparison.Ordinal))
                    _editingValue = newValue;

                if (Event.current.type == EventType.KeyDown)
                {
                    if (Event.current.keyCode == KeyCode.Escape)
                    {
                        CommitEdit(model, false);
                        Event.current.Use();
                    }
                }

                if (Event.current.type == EventType.MouseDown && !cellRect.Contains(Event.current.mousePosition))
                    CommitEdit(model, true);

                return;
            }

            var style = hasIssue ? _errorStyle : _cellStyle;
            EditorGUI.LabelField(cellRect, new GUIContent(value, hasIssue ? issueMsg : BuildColumnTooltip(model, c)),
                style);

            if (Event.current.type == EventType.MouseDown && cellRect.Contains(Event.current.mousePosition))
            {
                if (Event.current.clickCount >= 2)
                {
                    BeginEdit(model, r, c, value);
                    Event.current.Use();
                }
                else if (Event.current.button == 0)
                {
                    CommitEdit(model, true);
                    SelectCell(r, c, scrollIntoView: false);
                    Event.current.Use();
                }
            }
        }

        void DrawDropdownCell(ExcelSheetModel model, int r, int c, ExcelRowModel row, Rect cellRect, string value,
            string[] options)
        {
            var display = BuildDropdownLabels(options, value, out int selectedIndex);
            EditorGUI.BeginChangeCheck();
            int newIndex = EditorGUI.Popup(cellRect, selectedIndex, display, _popupStyle);
            if (EditorGUI.EndChangeCheck())
            {
                string newValue = newIndex <= 0 ? string.Empty : options[newIndex - 1];
                SetCellValue(model, r, c, row, value, newValue);
            }

            if (Event.current.type == EventType.MouseDown && cellRect.Contains(Event.current.mousePosition))
                SelectCell(r, c, scrollIntoView: false);
        }

        static string[] BuildDropdownLabels(string[] options, string currentValue, out int selectedIndex)
        {
            var labels = new string[options.Length + 1];
            labels[0] = string.Empty;
            selectedIndex = 0;
            for (int i = 0; i < options.Length; i++)
            {
                labels[i + 1] = options[i];
                if (selectedIndex == 0 && string.Equals(options[i], currentValue, StringComparison.OrdinalIgnoreCase))
                    selectedIndex = i + 1;
            }

            if (selectedIndex == 0 && !string.IsNullOrEmpty(currentValue))
            {
                labels = new string[options.Length + 2];
                labels[0] = string.Empty;
                labels[1] = currentValue + " (当前)";
                selectedIndex = 1;
                for (int i = 0; i < options.Length; i++)
                    labels[i + 2] = options[i];
            }

            return labels;
        }

        void SetCellValue(ExcelSheetModel model, int row, int col, ExcelRowModel rowModel, string oldValue,
            string newValue)
        {
            newValue ??= string.Empty;
            if (string.Equals(oldValue, newValue, StringComparison.Ordinal))
                return;

            rowModel.EnsureColumnCount(model.ColumnCount);
            History?.RecordCellChange(row, col, oldValue, newValue);
            rowModel.Cells[col] = newValue;
            model.IsDirty = true;
            OnModelChanged?.Invoke();
        }

        static void DrawActiveCellBorder(Rect cellRect)
        {
            Color border = new Color(0.2f, 0.55f, 1f, 0.95f);
            EditorGUI.DrawRect(new Rect(cellRect.x, cellRect.y, cellRect.width, 2f), border);
            EditorGUI.DrawRect(new Rect(cellRect.x, cellRect.yMax - 2f, cellRect.width, 2f), border);
            EditorGUI.DrawRect(new Rect(cellRect.x, cellRect.y, 2f, cellRect.height), border);
            EditorGUI.DrawRect(new Rect(cellRect.xMax - 2f, cellRect.y, 2f, cellRect.height), border);
        }

        void BeginEdit(ExcelSheetModel model, int row, int col, string value)
        {
            CommitEdit(model, true);
            _editingRow = row;
            _editingCol = col;
            _editingValue = value ?? string.Empty;
            EditorGUI.FocusTextInControl("LubanCellEdit");
        }

        void CommitEdit(ExcelSheetModel model, bool apply)
        {
            if (_editingRow < 0 || _editingCol < 0)
                return;

            if (apply && model != null && _editingRow < model.Rows.Count)
            {
                var row = model.Rows[_editingRow];
                if (!row.IsMeta)
                {
                    row.EnsureColumnCount(model.ColumnCount);
                    string oldValue = row.Cells[_editingCol];
                    string newValue = _editingValue ?? string.Empty;
                    if (!string.Equals(oldValue, newValue, StringComparison.Ordinal))
                    {
                        History?.RecordCellChange(_editingRow, _editingCol, oldValue, newValue);
                        row.Cells[_editingCol] = newValue;
                        model.IsDirty = true;
                        OnModelChanged?.Invoke();
                    }
                }
            }

            _editingRow = -1;
            _editingCol = -1;
            _editingValue = string.Empty;
            GUI.FocusControl(null);
        }

        void SelectRow(int row, Event evt)
        {
            bool shift = evt != null && evt.shift;
            bool ctrl = evt != null && (evt.control || evt.command);

            if (shift && _anchorRow >= 0)
            {
                _selectedRows.Clear();
                int min = Math.Min(_anchorRow, row);
                int max = Math.Max(_anchorRow, row);
                for (int i = min; i <= max; i++)
                    _selectedRows.Add(i);
            }
            else if (ctrl)
            {
                if (!_selectedRows.Add(row))
                    _selectedRows.Remove(row);
                _anchorRow = row;
            }
            else
            {
                _selectedRows.Clear();
                _selectedRows.Add(row);
                _anchorRow = row;
            }
        }

        void HandleColumnResize(ExcelSheetModel model)
        {
            if (_resizingCol < 0 || model == null)
                return;

            if (Event.current.type == EventType.MouseDrag)
            {
                float delta = Event.current.mousePosition.x - _resizeStartX;
                SetColWidth(_resizingCol, Mathf.Clamp(_resizeStartWidth + delta, MinColWidth, MaxColWidth));
                Event.current.Use();
            }
            else if (Event.current.type == EventType.MouseUp)
            {
                PersistColWidths(model);
                _resizingCol = -1;
                Event.current.Use();
            }
        }

        void HandleContextMenu(ExcelSheetModel model, bool editable)
        {
            if (!editable || model == null)
                return;
            if (Event.current.type != EventType.ContextClick)
                return;

            var menu = new GenericMenu();
            menu.AddItem(new GUIContent("在上方插入行"), false, () => InsertRelative(model, 0));
            menu.AddItem(new GUIContent("在下方插入行"), false, () => InsertRelative(model, 1));
            menu.AddItem(new GUIContent("复制行"), false, () => DuplicateSelected(model));
            menu.AddSeparator("");
            menu.AddItem(new GUIContent("删除行"), false, () => RequestDelete?.Invoke());
            menu.AddSeparator("");
            menu.AddItem(new GUIContent("复制"), false, () => TryCopySelection(model));
            menu.AddItem(new GUIContent("粘贴"), false, () => TryPaste(model, true));
            menu.ShowAsContext();
            Event.current.Use();
        }

        void InsertRelative(ExcelSheetModel model, int offset)
        {
            int row = SelectedRow;
            int insertAt = row < 0 ? -1 : row + offset;
            if (insertAt >= 0 && insertAt < model.Rows.Count && model.Rows[insertAt].IsMeta)
                insertAt = -1;

            var added = model.AddDataRow(insertAt);
            int actual = model.Rows.IndexOf(added);
            History?.RecordRowInsert(actual, added);
            _selectedRows.Clear();
            _selectedRows.Add(actual);
            OnModelChanged?.Invoke();
            OnStatus?.Invoke("已新增数据行");
        }

        void DuplicateSelected(ExcelSheetModel model)
        {
            int row = SelectedRow;
            if (row < 0)
                return;
            var copy = model.DuplicateRow(row);
            if (copy == null)
                return;
            int actual = model.Rows.IndexOf(copy);
            History?.RecordRowInsert(actual, copy);
            _selectedRows.Clear();
            _selectedRows.Add(actual);
            OnModelChanged?.Invoke();
            OnStatus?.Invoke("已复制行");
        }

        void HandleClipboardKeyboard(ExcelSheetModel model, bool editable)
        {
            var evt = Event.current;
            if (evt.type != EventType.KeyDown || _editingRow >= 0)
                return;

            bool ctrl = evt.control || evt.command;
            if (ctrl && evt.keyCode == KeyCode.C)
            {
                if (TryCopySelection(model))
                    evt.Use();
            }
            else if (ctrl && evt.keyCode == KeyCode.V && editable)
            {
                if (TryPaste(model, true))
                    evt.Use();
            }
        }

        bool TryMoveCell(ExcelSheetModel model, int deltaRow, int deltaCol)
        {
            if (model == null || model.ColumnCount <= 0)
                return false;

            int row = ActiveRow;
            int col = ActiveCol;
            if (row < 0 || col < 0)
            {
                if (!TryGetFirstDataCell(model, out row, out col))
                    return false;
            }

            if (deltaCol != 0)
            {
                col += deltaCol;
                while (col >= model.ColumnCount)
                {
                    col = 0;
                    row += 1;
                }

                while (col < 0)
                {
                    col = model.ColumnCount - 1;
                    row -= 1;
                }
            }

            if (deltaRow != 0)
            {
                row += deltaRow;
                while (row >= 0 && row < model.Rows.Count && model.Rows[row].IsMeta)
                    row += deltaRow > 0 ? 1 : -1;
            }

            if (row < 0 || row >= model.Rows.Count || model.Rows[row].IsMeta)
                return false;
            if (col < 0 || col >= model.ColumnCount)
                return false;

            SelectCell(row, col);
            OnStatus?.Invoke($"单元格 R{row + 1} C{col + 1}");
            return true;
        }

        static bool TryGetFirstDataCell(ExcelSheetModel model, out int row, out int col)
        {
            row = -1;
            col = 0;
            for (int r = 0; r < model.Rows.Count; r++)
            {
                if (model.Rows[r].IsMeta)
                    continue;
                row = r;
                return true;
            }

            return false;
        }

        void EnsureColumnWidths(ExcelSheetModel model)
        {
            if (_colWidths != null && _colWidths.Length == model.ColumnCount)
                return;

            _colWidths = new float[model.ColumnCount];
            string key = PrefColWidthPrefix + (model.FilePath ?? string.Empty) + "|"
                + (model.SheetName ?? string.Empty);
            string saved = EditorPrefs.GetString(key, string.Empty);
            string[] parts = string.IsNullOrEmpty(saved) ? Array.Empty<string>() : saved.Split(',');
            for (int i = 0; i < model.ColumnCount; i++)
            {
                if (i < parts.Length && float.TryParse(parts[i], out float w))
                    _colWidths[i] = Mathf.Clamp(w, MinColWidth, MaxColWidth);
                else
                    _colWidths[i] = DefaultColWidth;
            }
        }

        void PersistColWidths(ExcelSheetModel model)
        {
            if (model == null || _colWidths == null)
                return;
            string key = PrefColWidthPrefix + (model.FilePath ?? string.Empty) + "|"
                + (model.SheetName ?? string.Empty);
            EditorPrefs.SetString(key, string.Join(",", Array.ConvertAll(_colWidths, w => w.ToString("0.##"))));
        }

        float GetColWidth(int col)
        {
            if (_colWidths == null || col < 0 || col >= _colWidths.Length)
                return DefaultColWidth;
            return _colWidths[col];
        }

        void SetColWidth(int col, float width)
        {
            if (_colWidths == null || col < 0 || col >= _colWidths.Length)
                return;
            _colWidths[col] = width;
        }

        float SumColumnWidths(int count)
        {
            return SumColumnWidths(0, count);
        }

        float SumColumnWidths(int fromInclusive, int toExclusive)
        {
            float sum = 0f;
            if (_colWidths == null)
                return sum;
            for (int i = fromInclusive; i < toExclusive && i < _colWidths.Length; i++)
                sum += _colWidths[i];
            return sum;
        }

        static string BuildColumnTooltip(ExcelSheetModel model, int col)
        {
            string name = model.GetFieldName(col);
            string type = model.GetFieldType(col);
            string comment = model.GetFieldComment(col);
            var sb = new StringBuilder();
            sb.Append(name);
            if (!string.IsNullOrEmpty(type))
                sb.Append("  [").Append(type).Append(']');
            if (!string.IsNullOrEmpty(comment))
                sb.Append("\n").Append(comment);
            return sb.ToString();
        }

        static void EnsureStyles()
        {
            if (_metaStyle == null)
            {
                _metaStyle = new GUIStyle(EditorStyles.textField)
                {
                    normal = { textColor = new Color(0.55f, 0.55f, 0.55f) },
                    alignment = TextAnchor.MiddleCenter
                };
            }

            if (_cellStyle == null)
            {
                _cellStyle = new GUIStyle(EditorStyles.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    clipping = TextClipping.Clip
                };
            }

            if (_editStyle == null)
            {
                _editStyle = new GUIStyle(EditorStyles.textField)
                {
                    alignment = TextAnchor.MiddleCenter
                };
            }

            if (_rowHeaderStyle == null)
            {
                _rowHeaderStyle = new GUIStyle(EditorStyles.miniButton)
                {
                    alignment = TextAnchor.MiddleCenter
                };
            }

            if (_headerStyle == null)
            {
                _headerStyle = new GUIStyle(EditorStyles.toolbarButton)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold
                };
            }

            if (_fieldHeaderStyle == null)
            {
                _fieldHeaderStyle = new GUIStyle(EditorStyles.toolbarButton)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    clipping = TextClipping.Clip
                };
            }

            if (_errorStyle == null)
            {
                _errorStyle = new GUIStyle(EditorStyles.label)
                {
                    normal = { textColor = new Color(0.85f, 0.25f, 0.25f) },
                    alignment = TextAnchor.MiddleCenter,
                    clipping = TextClipping.Clip
                };
            }

            if (_popupStyle == null)
            {
                _popupStyle = new GUIStyle(EditorStyles.popup)
                {
                    alignment = TextAnchor.MiddleCenter
                };
            }
        }
    }
}
