using cfg;

namespace Game.Core.Internal
{
    internal static class LocalizationTableReader
    {
        public static bool TryFindRow(TbLocalization table, string key, out Localization row)
        {
            row = null;
            if (table == null || string.IsNullOrEmpty(key))
                return false;

            row = table.GetOrDefault(key);
            return row != null;
        }

        public static bool TryResolve(TbLocalization table, string key, GameLanguage language, out string value)
        {
            value = null;
            if (!TryFindRow(table, key, out Localization row))
                return false;

            return TryResolve(row, language, out value);
        }

        public static bool ContainsKey(TbLocalization table, string key)
        {
            return TryFindRow(table, key, out _);
        }

        public static int GetRowCount(TbLocalization table)
        {
            return table?.DataList?.Count ?? 0;
        }

        public static int GetExportCodeCount(TbLocalization table)
        {
            if (table?.DataList == null)
                return 0;

            int count = 0;
            for (int i = 0; i < table.DataList.Count; i++)
            {
                if (table.DataList[i].ExportCode)
                    count++;
            }

            return count;
        }

        private static bool TryResolve(Localization row, GameLanguage language, out string value)
        {
            value = GetLanguageValue(row, language);
            if (!string.IsNullOrEmpty(value))
                return true;

            if (language != GameLanguage.ZhCN)
                value = row.ZhCn;

            return !string.IsNullOrEmpty(value);
        }

        private static string GetLanguageValue(Localization row, GameLanguage language)
        {
            return language switch
            {
                GameLanguage.ZhCN => row.ZhCn,
                GameLanguage.ZhTW => row.ZhTw,
                GameLanguage.En => row.En,
                GameLanguage.Ko => row.Ko,
                _ => row.ZhCn,
            };
        }
    }
}
