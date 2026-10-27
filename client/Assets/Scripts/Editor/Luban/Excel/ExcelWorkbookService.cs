using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Game.Editor.Luban.Excel
{
    /// <summary>
    /// 轻量 xlsx 读写（不依赖 ClosedXML），满足 Luban 配表编辑需求。
    /// </summary>
    public static class ExcelWorkbookService
    {
        static readonly XNamespace MainNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        static readonly XNamespace RelNs = "http://schemas.openxmlformats.org/package/2006/relationships";
        static readonly XNamespace OfficeRelNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        static readonly Regex CellRefRegex = new Regex(@"^([A-Z]+)(\d+)$", RegexOptions.Compiled);

        public static IEnumerable<string> ListExcelFiles(string datasDir)
        {
            if (string.IsNullOrEmpty(datasDir) || !Directory.Exists(datasDir))
                return Array.Empty<string>();

            return Directory.GetFiles(datasDir, "*.xlsx", SearchOption.TopDirectoryOnly)
                .Where(p => !Path.GetFileName(p).StartsWith("~$", StringComparison.Ordinal))
                .OrderBy(p => Path.GetFileName(p), StringComparer.OrdinalIgnoreCase);
        }

        public static List<string> ListSheetNames(string filePath)
        {
            var names = new List<string>();
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                return names;

            using (var zip = ZipFile.OpenRead(filePath))
            {
                foreach (var sheet in ReadSheetEntries(zip))
                    names.Add(sheet.Name);
            }

            return names;
        }

        public static ExcelSheetModel Load(string filePath, string preferredSheetName = null)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                throw new FileNotFoundException("Excel 文件不存在", filePath);

            using (var zip = ZipFile.OpenRead(filePath))
            {
                var sharedStrings = ReadSharedStrings(zip);
                var sheets = ReadSheetEntries(zip);
                if (sheets.Count == 0)
                    throw new InvalidOperationException("Excel 中没有工作表：" + filePath);

                SheetEntry selected = null;
                if (!string.IsNullOrEmpty(preferredSheetName))
                    selected = sheets.FirstOrDefault(s =>
                        string.Equals(s.Name, preferredSheetName, StringComparison.OrdinalIgnoreCase));

                if (selected == null)
                {
                    selected = sheets.FirstOrDefault(s => SheetHasLubanHeader(zip, s, sharedStrings))
                               ?? sheets[0];
                }

                var grid = ReadSheetGrid(zip, selected, sharedStrings);
                var model = new ExcelSheetModel
                {
                    FilePath = filePath,
                    SheetName = selected.Name,
                    IsDirty = false
                };

                foreach (var sheet in sheets)
                    model.AvailableSheetNames.Add(sheet.Name);

                int colCount = 0;
                foreach (var row in grid)
                    colCount = Math.Max(colCount, row.Count);
                model.SetColumnCount(colCount);

                foreach (var cells in grid)
                {
                    while (cells.Count < colCount)
                        cells.Add(string.Empty);
                    var row = new ExcelRowModel(IsMetaRow(cells));
                    row.Cells.AddRange(cells);
                    model.Rows.Add(row);
                }

                model.RefreshMetaCache();
                return model;
            }
        }

        public static void Save(ExcelSheetModel model)
        {
            if (model == null)
                throw new ArgumentNullException(nameof(model));
            if (string.IsNullOrEmpty(model.FilePath))
                throw new InvalidOperationException("未指定 Excel 路径");

            string sheetName = string.IsNullOrEmpty(model.SheetName) ? "Sheet1" : model.SheetName;
            if (File.Exists(model.FilePath))
                SavePreservingWorkbook(model.FilePath, sheetName, model);
            else
                WriteMinimalXlsx(model.FilePath, sheetName, model);

            model.IsDirty = false;
        }

        /// <summary>
        /// 保留原 xlsx 中其他 Sheet/样式等部件，仅替换目标 Sheet 与 sharedStrings（追加新串）。
        /// </summary>
        static void SavePreservingWorkbook(string filePath, string sheetName, ExcelSheetModel model)
        {
            string tempPath = filePath + ".tmp";
            if (File.Exists(tempPath))
                File.Delete(tempPath);

            bool fallbackMinimal = false;
            using (var source = ZipFile.OpenRead(filePath))
            {
                var sheets = ReadSheetEntries(source);
                var target = sheets.FirstOrDefault(s =>
                    string.Equals(s.Name, sheetName, StringComparison.OrdinalIgnoreCase));
                if (target == null)
                {
                    // 找不到同名 Sheet：先关闭源文件再退回最小写，避免占用锁
                    fallbackMinimal = true;
                }
                else
                {
                    var shared = ReadSharedStrings(source);
                    var sharedIndex = new Dictionary<string, int>(StringComparer.Ordinal);
                    for (int i = 0; i < shared.Count; i++)
                    {
                        if (!sharedIndex.ContainsKey(shared[i]))
                            sharedIndex[shared[i]] = i;
                    }

                    int IndexOf(string value)
                    {
                        if (sharedIndex.TryGetValue(value, out int idx))
                            return idx;
                        idx = shared.Count;
                        shared.Add(value);
                        sharedIndex[value] = idx;
                        return idx;
                    }

                    for (int r = 0; r < model.Rows.Count; r++)
                    {
                        var row = model.Rows[r];
                        for (int c = 0; c < model.ColumnCount; c++)
                        {
                            string value = c < row.Cells.Count ? row.Cells[c] : string.Empty;
                            if (string.IsNullOrEmpty(value) || IsNumericOrBool(value))
                                continue;
                            IndexOf(value);
                        }
                    }

                    string sheetXml = BuildSheet(model, IndexOf);
                    string sharedXml = BuildSharedStringsXml(shared);
                    string targetPath = NormalizeZipPath(target.Path);
                    string sharedPath = "xl/sharedStrings.xml";

                    using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.ReadWrite))
                    using (var dest = new ZipArchive(fs, ZipArchiveMode.Create))
                    {
                        bool wroteShared = false;
                        foreach (var entry in source.Entries)
                        {
                            string path = NormalizeZipPath(entry.FullName);
                            if (string.Equals(path, targetPath, StringComparison.OrdinalIgnoreCase))
                            {
                                WriteEntry(dest, path, sheetXml);
                                continue;
                            }

                            if (string.Equals(path, sharedPath, StringComparison.OrdinalIgnoreCase))
                            {
                                WriteEntry(dest, path, sharedXml);
                                wroteShared = true;
                                continue;
                            }

                            CopyEntry(entry, dest);
                        }

                        if (!wroteShared)
                            WriteEntry(dest, sharedPath, sharedXml);
                    }
                }
            }

            if (fallbackMinimal)
            {
                WriteMinimalXlsx(filePath, sheetName, model);
                return;
            }

            if (File.Exists(filePath))
                File.Delete(filePath);
            File.Move(tempPath, filePath);
        }

        static void CopyEntry(ZipArchiveEntry source, ZipArchive dest)
        {
            var entry = dest.CreateEntry(source.FullName, CompressionLevel.Optimal);
            using (var input = source.Open())
            using (var output = entry.Open())
                input.CopyTo(output);
        }

        static string BuildSharedStringsXml(List<string> shared)
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb.Append("<sst xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" count=\"")
                .Append(shared.Count).Append("\" uniqueCount=\"").Append(shared.Count).Append("\">");
            foreach (var s in shared)
            {
                sb.Append("<si><t");
                if (s.Length > 0 && (char.IsWhiteSpace(s[0]) || char.IsWhiteSpace(s[s.Length - 1])))
                    sb.Append(" xml:space=\"preserve\"");
                sb.Append('>').Append(EscapeXml(s)).Append("</t></si>");
            }

            sb.Append("</sst>");
            return sb.ToString();
        }

        public static bool IsMetaRow(IList<string> cells)
        {
            if (cells == null || cells.Count == 0)
                return false;
            string first = cells[0] ?? string.Empty;
            return first.StartsWith("##", StringComparison.Ordinal);
        }

        static bool SheetHasLubanHeader(ZipArchive zip, SheetEntry sheet, List<string> sharedStrings)
        {
            var grid = ReadSheetGrid(zip, sheet, sharedStrings);
            if (grid.Count == 0 || grid[0].Count == 0)
                return false;
            return (grid[0][0] ?? string.Empty).StartsWith("##", StringComparison.Ordinal);
        }

        static List<SheetEntry> ReadSheetEntries(ZipArchive zip)
        {
            var result = new List<SheetEntry>();
            var workbookEntry = FindEntry(zip, "xl/workbook.xml");
            if (workbookEntry == null)
                return result;

            XDocument workbookDoc;
            using (var stream = workbookEntry.Open())
                workbookDoc = XDocument.Load(stream);

            var rels = ReadRelationships(zip, "xl/_rels/workbook.xml.rels");
            foreach (var sheetEl in workbookDoc.Root?.Elements(MainNs + "sheets").Elements(MainNs + "sheet") ?? Enumerable.Empty<XElement>())
            {
                string name = (string)sheetEl.Attribute("name") ?? "Sheet";
                string rId = (string)sheetEl.Attribute(OfficeRelNs + "id");
                if (string.IsNullOrEmpty(rId) || !rels.TryGetValue(rId, out string target))
                    continue;

                string path = ResolvePartPath(target);
                result.Add(new SheetEntry { Name = name, Path = path });
            }

            return result;
        }

        static string ResolvePartPath(string target)
        {
            target = (target ?? string.Empty).Replace('\\', '/');
            // 绝对路径: /xl/worksheets/sheet1.xml
            if (target.StartsWith("/"))
                return NormalizeZipPath(target);
            // 相对路径: worksheets/sheet1.xml
            return NormalizeZipPath("xl/" + target);
        }

        static Dictionary<string, string> ReadRelationships(ZipArchive zip, string relsPath)
        {
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            var entry = FindEntry(zip, relsPath);
            if (entry == null)
                return map;

            XDocument doc;
            using (var stream = entry.Open())
                doc = XDocument.Load(stream);

            foreach (var rel in doc.Root?.Elements(RelNs + "Relationship") ?? Enumerable.Empty<XElement>())
            {
                string id = (string)rel.Attribute("Id");
                string target = (string)rel.Attribute("Target");
                if (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(target))
                    map[id] = target.Replace('\\', '/');
            }

            return map;
        }

        static List<string> ReadSharedStrings(ZipArchive zip)
        {
            var list = new List<string>();
            var entry = FindEntry(zip, "xl/sharedStrings.xml");
            if (entry == null)
                return list;

            XDocument doc;
            using (var stream = entry.Open())
                doc = XDocument.Load(stream);

            foreach (var si in doc.Root?.Elements(MainNs + "si") ?? Enumerable.Empty<XElement>())
            {
                var texts = si.Descendants(MainNs + "t").Select(t => t.Value);
                list.Add(string.Concat(texts));
            }

            return list;
        }

        static List<List<string>> ReadSheetGrid(ZipArchive zip, SheetEntry sheet, List<string> sharedStrings)
        {
            var entry = FindEntry(zip, sheet.Path);
            if (entry == null)
                return new List<List<string>>();

            XDocument doc;
            using (var stream = entry.Open())
                doc = XDocument.Load(stream);

            var values = new Dictionary<(int row, int col), string>();
            int maxRow = 0;
            int maxCol = 0;

            foreach (var rowEl in doc.Root?.Element(MainNs + "sheetData")?.Elements(MainNs + "row") ?? Enumerable.Empty<XElement>())
            {
                foreach (var cellEl in rowEl.Elements(MainNs + "c"))
                {
                    string refer = (string)cellEl.Attribute("r");
                    if (!TryParseCellRef(refer, out int row, out int col))
                        continue;

                    string cellType = (string)cellEl.Attribute("t");
                    string raw = cellEl.Element(MainNs + "v")?.Value ?? string.Empty;
                    string text;

                    if (cellType == "s")
                    {
                        if (int.TryParse(raw, out int idx) && idx >= 0 && idx < sharedStrings.Count)
                            text = sharedStrings[idx];
                        else
                            text = string.Empty;
                    }
                    else if (cellType == "inlineStr")
                    {
                        text = string.Concat(cellEl.Descendants(MainNs + "t").Select(t => t.Value));
                    }
                    else if (cellType == "b")
                    {
                        text = raw == "1" || string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase)
                            ? "true"
                            : "false";
                    }
                    else
                    {
                        text = NormalizeNumberText(raw);
                    }

                    values[(row, col)] = text ?? string.Empty;
                    maxRow = Math.Max(maxRow, row);
                    maxCol = Math.Max(maxCol, col);
                }
            }

            var grid = new List<List<string>>(maxRow);
            for (int r = 1; r <= maxRow; r++)
            {
                var row = new List<string>(maxCol);
                for (int c = 1; c <= maxCol; c++)
                {
                    values.TryGetValue((r, c), out string value);
                    row.Add(value ?? string.Empty);
                }

                grid.Add(row);
            }

            while (grid.Count > 0 && grid[grid.Count - 1].All(string.IsNullOrEmpty))
                grid.RemoveAt(grid.Count - 1);

            return grid;
        }

        static void WriteMinimalXlsx(string filePath, string sheetName, ExcelSheetModel model)
        {
            string tempPath = filePath + ".tmp";
            if (File.Exists(tempPath))
                File.Delete(tempPath);

            var shared = new List<string>();
            var sharedIndex = new Dictionary<string, int>(StringComparer.Ordinal);

            int IndexOf(string value)
            {
                if (sharedIndex.TryGetValue(value, out int idx))
                    return idx;
                idx = shared.Count;
                shared.Add(value);
                sharedIndex[value] = idx;
                return idx;
            }

            using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.ReadWrite))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                WriteEntry(zip, "[Content_Types].xml", BuildContentTypes());
                WriteEntry(zip, "_rels/.rels", BuildRootRels());
                WriteEntry(zip, "xl/workbook.xml", BuildWorkbook(sheetName));
                WriteEntry(zip, "xl/_rels/workbook.xml.rels", BuildWorkbookRels());
                WriteEntry(zip, "xl/styles.xml", BuildStyles());
                WriteEntry(zip, "xl/sharedStrings.xml", BuildSharedStrings(shared, model, IndexOf));
                WriteEntry(zip, "xl/worksheets/sheet1.xml", BuildSheet(model, IndexOf));
            }

            if (File.Exists(filePath))
                File.Delete(filePath);
            File.Move(tempPath, filePath);
        }

        // BuildSharedStrings needs to collect strings while building sheet - fix order
        static string BuildSharedStrings(List<string> shared, ExcelSheetModel model, Func<string, int> indexOf)
        {
            // Pre-index all string cells
            for (int r = 0; r < model.Rows.Count; r++)
            {
                var row = model.Rows[r];
                for (int c = 0; c < model.ColumnCount; c++)
                {
                    string value = c < row.Cells.Count ? row.Cells[c] : string.Empty;
                    if (string.IsNullOrEmpty(value))
                        continue;
                    if (!IsNumericOrBool(value))
                        indexOf(value);
                }
            }

            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb.Append("<sst xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" count=\"")
                .Append(shared.Count).Append("\" uniqueCount=\"").Append(shared.Count).Append("\">");
            foreach (var s in shared)
            {
                sb.Append("<si><t");
                if (s.Length > 0 && (char.IsWhiteSpace(s[0]) || char.IsWhiteSpace(s[s.Length - 1])))
                    sb.Append(" xml:space=\"preserve\"");
                sb.Append('>').Append(EscapeXml(s)).Append("</t></si>");
            }

            sb.Append("</sst>");
            return sb.ToString();
        }

        static string BuildSheet(ExcelSheetModel model, Func<string, int> indexOf)
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");
            sb.Append("<sheetData>");

            for (int r = 0; r < model.Rows.Count; r++)
            {
                var row = model.Rows[r];
                int excelRow = r + 1;
                sb.Append("<row r=\"").Append(excelRow).Append("\">");
                for (int c = 0; c < model.ColumnCount; c++)
                {
                    string value = c < row.Cells.Count ? row.Cells[c] : string.Empty;
                    if (string.IsNullOrEmpty(value))
                        continue;

                    string refer = ToCellRef(excelRow, c + 1);
                    if (IsNumeric(value))
                    {
                        sb.Append("<c r=\"").Append(refer).Append("\"><v>")
                            .Append(EscapeXml(NormalizeNumberText(value))).Append("</v></c>");
                    }
                    else if (IsBool(value, out string boolRaw))
                    {
                        sb.Append("<c r=\"").Append(refer).Append("\" t=\"b\"><v>")
                            .Append(boolRaw).Append("</v></c>");
                    }
                    else
                    {
                        int idx = indexOf(value);
                        sb.Append("<c r=\"").Append(refer).Append("\" t=\"s\"><v>")
                            .Append(idx).Append("</v></c>");
                    }
                }

                sb.Append("</row>");
            }

            sb.Append("</sheetData></worksheet>");
            return sb.ToString();
        }

        static string BuildContentTypes()
        {
            return
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
                "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
                "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
                "<Override PartName=\"/xl/sharedStrings.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sharedStrings+xml\"/>" +
                "</Types>";
        }

        static string BuildRootRels()
        {
            return
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
                "</Relationships>";
        }

        static string BuildWorkbook(string sheetName)
        {
            return
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" " +
                "xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
                "<sheets><sheet name=\"" + EscapeXml(sheetName) + "\" sheetId=\"1\" r:id=\"rId1\"/></sheets>" +
                "</workbook>";
        }

        static string BuildWorkbookRels()
        {
            return
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
                "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/sharedStrings\" Target=\"sharedStrings.xml\"/>" +
                "<Relationship Id=\"rId3\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>" +
                "</Relationships>";
        }

        static string BuildStyles()
        {
            return
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
                "<fonts count=\"1\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font></fonts>" +
                "<fills count=\"1\"><fill><patternFill patternType=\"none\"/></fill></fills>" +
                "<borders count=\"1\"><border/></borders>" +
                "<cellStyleXfs count=\"1\"><xf/></cellStyleXfs>" +
                "<cellXfs count=\"1\"><xf/></cellXfs>" +
                "</styleSheet>";
        }

        static void WriteEntry(ZipArchive zip, string path, string content)
        {
            var entry = zip.CreateEntry(path, CompressionLevel.Optimal);
            using (var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false)))
                writer.Write(content);
        }

        static ZipArchiveEntry FindEntry(ZipArchive zip, string path)
        {
            path = NormalizeZipPath(path);
            return zip.Entries.FirstOrDefault(e =>
                string.Equals(NormalizeZipPath(e.FullName), path, StringComparison.OrdinalIgnoreCase));
        }

        static string NormalizeZipPath(string path)
        {
            return (path ?? string.Empty).Replace('\\', '/').TrimStart('/');
        }

        static bool TryParseCellRef(string refer, out int row, out int col)
        {
            row = 0;
            col = 0;
            if (string.IsNullOrEmpty(refer))
                return false;
            var m = CellRefRegex.Match(refer);
            if (!m.Success)
                return false;
            col = ColumnNameToIndex(m.Groups[1].Value);
            row = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
            return col > 0 && row > 0;
        }

        static int ColumnNameToIndex(string name)
        {
            int result = 0;
            foreach (char ch in name)
                result = result * 26 + (ch - 'A' + 1);
            return result;
        }

        static string ToCellRef(int row, int col)
        {
            return IndexToColumnName(col) + row.ToString(CultureInfo.InvariantCulture);
        }

        static string IndexToColumnName(int index)
        {
            var sb = new StringBuilder();
            int n = index;
            while (n > 0)
            {
                n--;
                sb.Insert(0, (char)('A' + n % 26));
                n /= 26;
            }

            return sb.ToString();
        }

        static string NormalizeNumberText(string raw)
        {
            if (string.IsNullOrEmpty(raw))
                return string.Empty;
            if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double d))
            {
                if (Math.Abs(d - Math.Round(d)) < 0.0000001)
                    return ((long)Math.Round(d)).ToString(CultureInfo.InvariantCulture);
                return d.ToString(CultureInfo.InvariantCulture);
            }

            return raw;
        }

        static bool IsNumericOrBool(string value) => IsNumeric(value) || IsBool(value, out _);

        static bool IsNumeric(string value)
        {
            return long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _)
                   || double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _);
        }

        static bool IsBool(string value, out string raw)
        {
            if (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase))
            {
                raw = "1";
                return true;
            }

            if (string.Equals(value, "false", StringComparison.OrdinalIgnoreCase))
            {
                raw = "0";
                return true;
            }

            raw = null;
            return false;
        }

        static string EscapeXml(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;
            return value
                .Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;")
                .Replace("\"", "&quot;")
                .Replace("'", "&apos;");
        }

        sealed class SheetEntry
        {
            public string Name;
            public string Path;
        }
    }
}
