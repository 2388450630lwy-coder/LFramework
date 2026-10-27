using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Game.Editor.Luban.Excel
{
    public readonly struct ExcelCellIssue
    {
        public ExcelCellIssue(int row, int col, string message)
        {
            Row = row;
            Col = col;
            Message = message ?? string.Empty;
        }

        public int Row { get; }
        public int Col { get; }
        public string Message { get; }
    }

    /// <summary>
    /// 按 ##type 对数据单元格做轻量校验。
    /// </summary>
    public static class ExcelSheetValidator
    {
        static readonly Regex IntRegex = new Regex(@"^-?\d+$", RegexOptions.Compiled);
        static readonly Regex FloatRegex = new Regex(@"^-?\d+(\.\d+)?$", RegexOptions.Compiled);

        public static bool TryValidateCell(ExcelSheetModel model, int row, int col, string value, out string error)
        {
            error = null;
            if (model == null || row < 0 || row >= model.Rows.Count || col < 0)
                return true;
            if (model.Rows[row].IsMeta)
                return true;

            string type = model.GetFieldType(col);
            if (string.IsNullOrWhiteSpace(type) || string.Equals(type, "##type", StringComparison.OrdinalIgnoreCase))
                return true;

            if (string.IsNullOrEmpty(value))
                return true;

            if (IsValidForType(type.Trim(), value))
                return true;

            error = $"列 {model.GetFieldName(col)} 期望类型 {type}，当前值无效";
            return false;
        }

        public static List<ExcelCellIssue> ValidateAll(ExcelSheetModel model)
        {
            var issues = new List<ExcelCellIssue>();
            if (model == null)
                return issues;

            var primaryKeys = new Dictionary<string, int>(StringComparer.Ordinal);
            int idCol = FindIdColumn(model);

            for (int r = 0; r < model.Rows.Count; r++)
            {
                var row = model.Rows[r];
                if (row.IsMeta)
                    continue;

                for (int c = 0; c < model.ColumnCount; c++)
                {
                    string value = c < row.Cells.Count ? row.Cells[c] : string.Empty;
                    if (!TryValidateCell(model, r, c, value, out string error))
                        issues.Add(new ExcelCellIssue(r, c, error));
                }

                if (idCol < 0)
                    continue;

                string key = idCol < row.Cells.Count ? row.Cells[idCol] : string.Empty;
                if (string.IsNullOrEmpty(key))
                {
                    issues.Add(new ExcelCellIssue(r, idCol, "主键为空"));
                    continue;
                }

                if (primaryKeys.TryGetValue(key, out int firstRow))
                {
                    issues.Add(new ExcelCellIssue(r, idCol, $"主键重复：{key}（首见于行 {firstRow + 1}）"));
                }
                else
                {
                    primaryKeys[key] = r;
                }
            }

            return issues;
        }

        public static bool TryParseGenerateError(string line, out string fileHint, out int row, out int col)
        {
            fileHint = null;
            row = -1;
            col = -1;
            if (string.IsNullOrEmpty(line))
                return false;

            // 常见 Luban/自定义：file.xlsx row=12 col=3 或 (12,3)
            var m = Regex.Match(line,
                @"(?<file>[\w\-]+\.xlsx).*?(?:row[=:\s]+|第)(?<row>\d+).*?(?:col[=:\s]+|列)(?<col>\d+)",
                RegexOptions.IgnoreCase);
            if (m.Success)
            {
                fileHint = m.Groups["file"].Value;
                row = int.Parse(m.Groups["row"].Value, CultureInfo.InvariantCulture) - 1;
                col = int.Parse(m.Groups["col"].Value, CultureInfo.InvariantCulture) - 1;
                return true;
            }

            m = Regex.Match(line, @"\((?<row>\d+)\s*,\s*(?<col>\d+)\)");
            if (m.Success)
            {
                row = int.Parse(m.Groups["row"].Value, CultureInfo.InvariantCulture) - 1;
                col = int.Parse(m.Groups["col"].Value, CultureInfo.InvariantCulture) - 1;
                return true;
            }

            return false;
        }

        static int FindIdColumn(ExcelSheetModel model)
        {
            for (int c = 0; c < model.FieldNames.Length; c++)
            {
                string name = model.FieldNames[c] ?? string.Empty;
                if (string.Equals(name, "id", StringComparison.OrdinalIgnoreCase))
                    return c;
            }

            return -1;
        }

        static bool IsValidForType(string type, string value)
        {
            string t = type.Trim().ToLowerInvariant();

            if (t.StartsWith("list,", StringComparison.Ordinal) || t.StartsWith("array,", StringComparison.Ordinal))
            {
                // 列表暂只检查非空片段；具体元素类型不强制
                return true;
            }

            switch (t)
            {
                case "int":
                case "int32":
                case "int64":
                case "long":
                case "byte":
                case "short":
                    return IntRegex.IsMatch(value);
                case "float":
                case "double":
                case "number":
                    return FloatRegex.IsMatch(value)
                           || double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _);
                case "bool":
                case "boolean":
                    return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)
                           || string.Equals(value, "false", StringComparison.OrdinalIgnoreCase)
                           || value == "0"
                           || value == "1";
                case "string":
                case "text":
                    return true;
                default:
                    // 枚举/自定义类型：不拦
                    return true;
            }
        }
    }
}
