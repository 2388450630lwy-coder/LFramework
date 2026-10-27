using cfg;

namespace Game.Core.Internal
{
    internal static class LocalizationTableReader
    {
        public static bool TryFindRow(TbLocalization table, int id, out Localization row)
        {
            row = null;
            if (table == null || id <= 0)
                return false;

            row = table.GetOrDefault(id);
            return row != null;
        }

        public static bool TryResolve(TbLocalization table, int id, GameLanguage language, out string value)
        {
            value = null;
            if (!TryFindRow(table, id, out Localization row))
                return false;

            string direct = GetLanguageValue(row, language);
            if (!string.IsNullOrEmpty(direct))
            {
                value = direct;
                return true;
            }

            if (language == GameLanguage.ZhCN)
                return false;

            string fallback = row.ZhCn;
            if (string.IsNullOrEmpty(fallback))
                return false;

            value = fallback;
            return true;
        }

        public static bool ContainsId(TbLocalization table, int id)
        {
            return TryFindRow(table, id, out _);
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

        static string GetLanguageValue(Localization row, GameLanguage language)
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
