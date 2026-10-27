using System;
using System.Collections.Generic;

namespace Game.Editor.Luban.Excel
{
    /// <summary>
    /// 推断列是否适合下拉编辑（bool / 枚举）。
    /// </summary>
    public static class ExcelColumnEditHint
    {
        static readonly HashSet<string> PrimitiveTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "int", "int32", "int64", "long", "byte", "short", "uint", "uint32", "uint64",
            "float", "double", "number", "bool", "boolean", "string", "text"
        };

        public static bool TryGetDropdownOptions(ExcelSheetModel model, int col, out string[] options)
        {
            options = null;
            if (model == null || col < 0 || col >= model.ColumnCount)
                return false;

            string type = model.GetFieldType(col);
            if (IsBoolType(type))
            {
                options = new[] { "true", "false" };
                return true;
            }

            if (IsPrimitiveOrContainer(type))
                return false;

            if (TryParseOptionsFromComment(model.GetFieldComment(col), out options))
                return options.Length > 0;

            options = CollectDistinctValues(model, col, maxCount: 64);
            return options.Length > 0;
        }

        public static bool IsBoolType(string type)
        {
            if (string.IsNullOrWhiteSpace(type))
                return false;
            string t = type.Trim().ToLowerInvariant();
            return t == "bool" || t == "boolean";
        }

        static bool IsPrimitiveOrContainer(string type)
        {
            if (string.IsNullOrWhiteSpace(type))
                return true;

            string t = type.Trim().ToLowerInvariant();
            if (PrimitiveTypes.Contains(t))
                return true;
            if (t.StartsWith("list", StringComparison.Ordinal)
                || t.StartsWith("array", StringComparison.Ordinal)
                || t.StartsWith("map", StringComparison.Ordinal)
                || t.StartsWith("set", StringComparison.Ordinal))
            {
                return true;
            }

            if (t.Contains("ref") || t.Contains("bean") || t.Contains("table"))
                return true;

            return false;
        }

        static bool TryParseOptionsFromComment(string comment, out string[] options)
        {
            options = Array.Empty<string>();
            if (string.IsNullOrWhiteSpace(comment))
                return false;

            string text = comment.Trim();
            int colon = text.IndexOf(':');
            if (colon >= 0 && colon < text.Length - 1)
                text = text.Substring(colon + 1).Trim();

            char split = text.Contains('|') ? '|' : text.Contains(';') ? ';' : ',';
            if (!text.Contains(split))
                return false;

            var list = new List<string>();
            foreach (string part in text.Split(split))
            {
                string item = part.Trim();
                if (!string.IsNullOrEmpty(item))
                    list.Add(item);
            }

            options = list.ToArray();
            return options.Length > 0;
        }

        static string[] CollectDistinctValues(ExcelSheetModel model, int col, int maxCount)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var ordered = new List<string>();

            for (int r = 0; r < model.Rows.Count; r++)
            {
                if (model.Rows[r].IsMeta)
                    continue;

                string value = col < model.Rows[r].Cells.Count ? model.Rows[r].Cells[col] : string.Empty;
                if (string.IsNullOrEmpty(value) || set.Contains(value))
                    continue;

                set.Add(value);
                ordered.Add(value);
                if (ordered.Count >= maxCount)
                    break;
            }

            return ordered.ToArray();
        }
    }
}
