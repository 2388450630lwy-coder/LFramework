using System;
using System.Collections.Generic;

namespace Game.Editor.Luban.Excel
{
    /// <summary>
    /// 轻量撤销/重做栈，记录单元格与行级变更。
    /// </summary>
    public sealed class ExcelEditHistory
    {
        const int MaxDepth = 100;

        readonly Stack<IEditAction> _undo = new Stack<IEditAction>();
        readonly Stack<IEditAction> _redo = new Stack<IEditAction>();

        public bool CanUndo
        {
            get
            {
                return _undo.Count > 0;
            }
        }

        public bool CanRedo
        {
            get
            {
                return _redo.Count > 0;
            }
        }

        public void Clear()
        {
            _undo.Clear();
            _redo.Clear();
        }

        public void RecordCellChange(int row, int col, string oldValue, string newValue)
        {
            if (row < 0 || col < 0)
                return;
            if (string.Equals(oldValue, newValue, StringComparison.Ordinal))
                return;

            Push(new CellChangeAction(row, col, oldValue ?? string.Empty, newValue ?? string.Empty));
        }

        public void RecordRowInsert(int index, ExcelRowModel row)
        {
            if (row == null || index < 0)
                return;
            Push(new RowInsertAction(index, row.Clone()));
        }

        public void RecordRowRemove(int index, ExcelRowModel row)
        {
            if (row == null || index < 0)
                return;
            Push(new RowRemoveAction(index, row.Clone()));
        }

        public bool Undo(ExcelSheetModel model)
        {
            if (model == null || _undo.Count == 0)
                return false;

            var action = _undo.Pop();
            action.Undo(model);
            _redo.Push(action);
            model.IsDirty = true;
            return true;
        }

        public bool Redo(ExcelSheetModel model)
        {
            if (model == null || _redo.Count == 0)
                return false;

            var action = _redo.Pop();
            action.Redo(model);
            _undo.Push(action);
            model.IsDirty = true;
            return true;
        }

        void Push(IEditAction action)
        {
            _undo.Push(action);
            _redo.Clear();
            if (_undo.Count <= MaxDepth)
                return;

            var items = _undo.ToArray();
            _undo.Clear();
            int keep = Math.Min(MaxDepth, items.Length);
            for (int i = keep - 1; i >= 0; i--)
                _undo.Push(items[i]);
        }

        interface IEditAction
        {
            void Undo(ExcelSheetModel model);
            void Redo(ExcelSheetModel model);
        }

        sealed class CellChangeAction : IEditAction
        {
            readonly int _row;
            readonly int _col;
            readonly string _oldValue;
            readonly string _newValue;

            public CellChangeAction(int row, int col, string oldValue, string newValue)
            {
                _row = row;
                _col = col;
                _oldValue = oldValue;
                _newValue = newValue;
            }

            public void Undo(ExcelSheetModel model)
            {
                SetCell(model, _oldValue);
            }

            public void Redo(ExcelSheetModel model)
            {
                SetCell(model, _newValue);
            }

            void SetCell(ExcelSheetModel model, string value)
            {
                if (_row < 0 || _row >= model.Rows.Count)
                    return;
                var row = model.Rows[_row];
                row.EnsureColumnCount(model.ColumnCount);
                if (_col < 0 || _col >= model.ColumnCount)
                    return;
                row.Cells[_col] = value ?? string.Empty;
            }
        }

        sealed class RowInsertAction : IEditAction
        {
            readonly int _index;
            readonly ExcelRowModel _row;

            public RowInsertAction(int index, ExcelRowModel row)
            {
                _index = index;
                _row = row;
            }

            public void Undo(ExcelSheetModel model)
            {
                if (_index >= 0 && _index < model.Rows.Count)
                    model.Rows.RemoveAt(_index);
            }

            public void Redo(ExcelSheetModel model)
            {
                model.InsertRow(_index, _row.Clone());
            }
        }

        sealed class RowRemoveAction : IEditAction
        {
            readonly int _index;
            readonly ExcelRowModel _row;

            public RowRemoveAction(int index, ExcelRowModel row)
            {
                _index = index;
                _row = row;
            }

            public void Undo(ExcelSheetModel model)
            {
                model.InsertRow(_index, _row.Clone());
            }

            public void Redo(ExcelSheetModel model)
            {
                if (_index >= 0 && _index < model.Rows.Count)
                    model.Rows.RemoveAt(_index);
            }
        }
    }
}
