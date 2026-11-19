using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;

internal static class SyncExcelDropdowns
{
    private static readonly XNamespace Excel = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string RuleOwner = "Luban";
    private const int LastExcelRow = 1048576;

    public static int Main(string[] args)
    {
        if (args.Length != 1)
        {
            Console.Error.WriteLine("用法：dotnet run --file SyncExcelDropdowns.cs -- <Excel 数据目录>");
            return 2;
        }

        var options = ReadEnumOptions(Path.Combine(args[0], "__enums__.xlsx"));
        options.Add("bool", "FALSE,TRUE");
        options.Add("boolean", "FALSE,TRUE");
        foreach (string workbook in Directory.EnumerateFiles(args[0], "*.xlsx").OrderBy(path => path))
        {
            string name = Path.GetFileName(workbook);
            if (name.StartsWith("__", StringComparison.Ordinal) || name.StartsWith("~$", StringComparison.Ordinal))
                continue;

            try
            {
                if (SyncWorkbook(workbook, options))
                    Console.WriteLine($"已同步 Excel 下拉框：{name}");
            }
            catch (IOException error)
            {
                Console.Error.WriteLine($"同步 {name} 失败。请保存并关闭工作簿后重试。{error.Message}");
                return 1;
            }
            catch (InvalidDataException error)
            {
                Console.Error.WriteLine($"同步 {name} 失败。{error.Message}");
                return 1;
            }
        }
        return 0;
    }

    private static Dictionary<string, string> ReadEnumOptions(string path)
    {
        using var workbook = ZipFile.OpenRead(path);
        var shared = ReadSharedStrings(workbook);
        var values = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var sheet = ReadXml(workbook.GetEntry("xl/worksheets/sheet1.xml")!);
        List<string>? current = null;
        foreach (XElement row in sheet.Root!.Element(Excel + "sheetData")!.Elements(Excel + "row"))
        {
            int number = (int)row.Attribute("r")!;
            if (number <= 3)
                continue;

            string name = ReadCell(row, $"B{number}", shared);
            if (name.Length > 0)
            {
                current = new List<string>();
                values.Add(name, current);
            }

            string member = ReadCell(row, $"H{number}", shared);
            if (member.Length > 0)
                current?.Add(member);
        }
        return values.ToDictionary(pair => pair.Key, pair => string.Join(',', pair.Value), StringComparer.Ordinal);
    }

    private static bool SyncWorkbook(string path, Dictionary<string, string> options)
    {
        var changedSheets = new Dictionary<string, XDocument>();
        using (var workbook = ZipFile.OpenRead(path))
        {
            var shared = ReadSharedStrings(workbook);
            foreach (var entry in workbook.Entries)
            {
                if (!entry.FullName.StartsWith("xl/worksheets/", StringComparison.Ordinal)
                    || !entry.FullName.EndsWith(".xml", StringComparison.Ordinal))
                    continue;

                var sheet = ReadXml(entry);
                if (SyncSheet(sheet.Root!, shared, options))
                    changedSheets.Add(entry.FullName, sheet);
            }
        }

        if (changedSheets.Count == 0)
            return false;

        string staged = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.Copy(path, staged);
            using (var workbook = ZipFile.Open(staged, ZipArchiveMode.Update))
            {
                foreach (var (pathInZip, sheet) in changedSheets)
                {
                    workbook.GetEntry(pathInZip)!.Delete();
                    using var stream = workbook.CreateEntry(pathInZip).Open();
                    sheet.Save(stream, SaveOptions.DisableFormatting);
                }
            }
            File.Move(staged, path, overwrite: true);
        }
        finally
        {
            File.Delete(staged);
        }
        return true;
    }

    private static bool SyncSheet(XElement sheet, string[] shared, Dictionary<string, string> options)
    {
        var rows = sheet.Element(Excel + "sheetData")!.Elements(Excel + "row");
        var typeRow = rows.FirstOrDefault(row => ReadCell(row, $"A{(int)row.Attribute("r")!}", shared) == "##type");
        if (typeRow == null)
            return false;

        int firstDataRow = (int)typeRow.Attribute("r")! + 1;
        foreach (XElement row in typeRow.ElementsAfterSelf().TakeWhile(row =>
            ReadCell(row, $"A{(int)row.Attribute("r")!}", shared).StartsWith("##", StringComparison.Ordinal)))
        {
            firstDataRow = (int)row.Attribute("r")! + 1;
        }

        XName ruleName = Excel + "dataValidation";
        var existing = sheet.Element(Excel + "dataValidations");
        var generated = new List<XElement>();
        foreach (XElement cell in typeRow.Elements(Excel + "c"))
        {
            string type = ReadValue(cell, shared).Split('#', 2)[0];
            if (!options.TryGetValue(type, out string? values) || values.Length == 0)
                continue;
            if (values.Length > 255)
                throw new InvalidDataException($"枚举 {type} 超出 Excel 内联下拉列表的 255 字符上限。");

            string column = ((string)cell.Attribute("r")!).TrimEnd("0123456789".ToCharArray());
            generated.Add(new XElement(ruleName, new XAttribute("type", "list"),
                new XAttribute("allowBlank", "1"), new XAttribute("showErrorMessage", "1"),
                new XAttribute("promptTitle", RuleOwner),
                new XAttribute("sqref", $"{column}{firstDataRow}:{column}{LastExcelRow}"),
                new XElement(Excel + "formula1", $"\"{values}\"")));
        }

        if (generated.Count == 0 && (existing == null || !existing.Elements(ruleName)
            .Any(rule => (string?)rule.Attribute("promptTitle") == RuleOwner)))
            return false;

        var ranges = generated.Select(rule => (string?)rule.Attribute("sqref")).ToHashSet();
        var rules = existing?.Elements(ruleName).Where(rule =>
            (string?)rule.Attribute("promptTitle") != RuleOwner
            && ((string?)rule.Attribute("type") != "list" || !ranges.Contains((string?)rule.Attribute("sqref"))))
            .Concat(generated).ToArray() ?? generated.ToArray();
        var updated = new XElement(Excel + "dataValidations", new XAttribute("count", rules.Length), rules);
        if (XNode.DeepEquals(existing, updated))
            return false;

        if (existing != null)
        {
            if (rules.Length == 0)
                existing.Remove();
            else
                existing.ReplaceWith(updated);
        }
        else
        {
            // Excel requires validations after sheet data, merges and conditional formatting.
            var previous = sheet.Elements().Last(element => element.Name.LocalName is
                "sheetData" or "sheetCalcPr" or "sheetProtection" or "protectedRanges" or "scenarios"
                or "autoFilter" or "sortState" or "dataConsolidate" or "customSheetViews"
                or "mergeCells" or "phoneticPr" or "conditionalFormatting");
            previous.AddAfterSelf(updated);
        }
        return true;
    }

    private static XDocument ReadXml(ZipArchiveEntry entry)
    {
        using var stream = entry.Open();
        return XDocument.Load(stream, LoadOptions.PreserveWhitespace);
    }

    private static string[] ReadSharedStrings(ZipArchive workbook)
    {
        var entry = workbook.GetEntry("xl/sharedStrings.xml");
        return entry == null ? Array.Empty<string>() : ReadXml(entry).Root!.Elements(Excel + "si")
            .Select(item => string.Concat(item.Descendants(Excel + "t").Select(text => text.Value))).ToArray();
    }

    private static string ReadCell(XElement row, string address, string[] shared)
    {
        var cell = row.Elements(Excel + "c").FirstOrDefault(cell => (string?)cell.Attribute("r") == address);
        return cell == null ? string.Empty : ReadValue(cell, shared);
    }

    private static string ReadValue(XElement cell, string[] shared)
    {
        string raw = (string?)cell.Element(Excel + "v") ?? string.Empty;
        return (string?)cell.Attribute("t") switch
        {
            "s" => shared[int.Parse(raw)].Trim(),
            "inlineStr" => string.Concat(cell.Descendants(Excel + "t").Select(text => text.Value)).Trim(),
            _ => raw.Trim(),
        };
    }
}
