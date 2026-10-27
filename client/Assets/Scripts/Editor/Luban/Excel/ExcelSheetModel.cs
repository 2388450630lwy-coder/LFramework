using System;
using System.Collections.Generic;

namespace Game.Editor.Luban.Excel
{
    public sealed class ExcelSheetModel
    {
        public string FilePath { get; set; }
        public string SheetName { get; set; }
        public List<string> AvailableSheetNames { get; } = new List<string>();
        public int ColumnCount { get; private set; }
        public List<ExcelRowModel> Rows { get; } = new List<ExcelRowModel>();
        public bool IsDirty { get; set; }
        public bool CollapseMetaRows { get; set; } = true;

        public string[] FieldNames { get; private set; } = Array.Empty<string>();
        public string[] FieldTypes { get; private set; } = Array.Empty<string>();
        public string[] FieldComments { get; private set; } = Array.Empty<string>();

        public void SetColumnCount(int count)
        {
            ColumnCount = Math.Max(0, count);
            foreach (var row in Rows)
                row.EnsureColumnCount(ColumnCount);

            RefreshMetaCache();
        }

        public void RefreshMetaCache()
        {
            FieldNames = ReadMetaRowValues("##var");
            FieldTypes = ReadMetaRowValues("##type");
            FieldComments = ReadMetaRowValues("##");
            if (FieldComments.Length == 0)
                FieldComments = ReadMetaRowValues("##comment");
        }

        public string GetFieldName(int column)
        {
            if (column < 0 || column >= FieldNames.Length)
                return ExcelColumnUtility.ToColumnName(column);
            string name = FieldNames[column];
            if (string.IsNullOrEmpty(name) || name.StartsWith("##", StringComparison.Ordinal))
                return ExcelColumnUtility.ToColumnName(column);
            return name;
        }

        public string GetFieldType(int column)
        {
            if (column < 0 || column >= FieldTypes.Length)
                return string.Empty;
            string type = FieldTypes[column] ?? string.Empty;
            if (type.StartsWith("##", StringComparison.Ordinal))
                return string.Empty;
            return type;
        }

        public string GetFieldComment(int column)
        {
            if (column < 0 || column >= FieldComments.Length)
                return string.Empty;
            string comment = FieldComments[column] ?? string.Empty;
            if (comment.StartsWith("##", StringComparison.Ordinal))
                return string.Empty;
            return comment;
        }

        public int CountDataRows()
        {
            int count = 0;
            foreach (var row in Rows)
            {
                if (!row.IsMeta)
                    count++;
            }

            return count;
        }

        public ExcelRowModel AddDataRow(int insertIndex = -1)
        {
            var row = new ExcelRowModel(false);
            row.EnsureColumnCount(ColumnCount);
            if (insertIndex < 0 || insertIndex > Rows.Count)
                Rows.Add(row);
            else
                Rows.Insert(insertIndex, row);
            IsDirty = true;
            return row;
        }

        public ExcelRowModel InsertRow(int insertIndex, ExcelRowModel row)
        {
            if (row == null)
                throw new ArgumentNullException(nameof(row));

            row.EnsureColumnCount(ColumnCount);
            if (insertIndex < 0 || insertIndex > Rows.Count)
                Rows.Add(row);
            else
                Rows.Insert(insertIndex, row);
            IsDirty = true;
            return row;
        }

        public bool RemoveRow(int index)
        {
            if (index < 0 || index >= Rows.Count)
                return false;
            if (Rows[index].IsMeta)
                return false;
            Rows.RemoveAt(index);
            IsDirty = true;
            return true;
        }

        public ExcelRowModel DuplicateRow(int index)
        {
            if (index < 0 || index >= Rows.Count)
                return null;
            if (Rows[index].IsMeta)
                return null;

            var source = Rows[index];
            var copy = new ExcelRowModel(false);
            copy.EnsureColumnCount(ColumnCount);
            for (int i = 0; i < ColumnCount; i++)
                copy.Cells[i] = i < source.Cells.Count ? source.Cells[i] : string.Empty;

            Rows.Insert(index + 1, copy);
            IsDirty = true;
            return copy;
        }

        string[] ReadMetaRowValues(string tag)
        {
            foreach (var row in Rows)
            {
                if (!row.IsMeta || row.Cells.Count == 0)
                    continue;

                string first = row.Cells[0] ?? string.Empty;
                if (!string.Equals(first, tag, StringComparison.OrdinalIgnoreCase))
                    continue;

                var values = new string[ColumnCount];
                for (int c = 0; c < ColumnCount; c++)
                    values[c] = c < row.Cells.Count ? (row.Cells[c] ?? string.Empty) : string.Empty;
                return values;
            }

            return Array.Empty<string>();
        }
    }

    public sealed class ExcelRowModel
    {
        public bool IsMeta { get; }
        public List<string> Cells { get; } = new List<string>();

        public ExcelRowModel(bool isMeta)
        {
            IsMeta = isMeta;
        }

        public ExcelRowModel Clone()
        {
            var copy = new ExcelRowModel(IsMeta);
            copy.Cells.AddRange(Cells);
            return copy;
        }

        public void EnsureColumnCount(int count)
        {
            while (Cells.Count < count)
                Cells.Add(string.Empty);
            if (Cells.Count > count)
                Cells.RemoveRange(count, Cells.Count - count);
        }
    }

    public static class ExcelColumnUtility
    {
        public static string ToColumnName(int zeroBasedIndex)
        {
            int n = zeroBasedIndex;
            string s = string.Empty;
            do
            {
                s = (char)('A' + n % 26) + s;
                n = n / 26 - 1;
            } while (n >= 0);

            return s;
        }
    }
}
