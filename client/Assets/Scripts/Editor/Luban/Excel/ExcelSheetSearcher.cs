using System;
using System.Collections.Generic;

namespace Game.Editor.Luban.Excel
{
    public readonly struct ExcelSearchMatch
    {
        public ExcelSearchMatch(int row, int col, string value)
        {
            Row = row;
            Col = col;
            Value = value ?? string.Empty;
        }

        public int Row { get; }
        public int Col { get; }
        public string Value { get; }
    }

    /// <summary>
    /// 当前 Sheet 内单元格搜索。
    /// </summary>
    public static class ExcelSheetSearcher
    {
        public static List<ExcelSearchMatch> FindAll(ExcelSheetModel model, string query, bool caseSensitive = false)
        {
            var results = new List<ExcelSearchMatch>();
            if (model == null || string.IsNullOrWhiteSpace(query))
                return results;

            var comparison = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

            for (int r = 0; r < model.Rows.Count; r++)
            {
                var row = model.Rows[r];
                if (row.IsMeta)
                    continue;

                for (int c = 0; c < model.ColumnCount; c++)
                {
                    string value = c < row.Cells.Count ? row.Cells[c] : string.Empty;
                    if (string.IsNullOrEmpty(value))
                        continue;
                    if (value.IndexOf(query, comparison) >= 0)
                        results.Add(new ExcelSearchMatch(r, c, value));
                }
            }

            return results;
        }
    }
}
