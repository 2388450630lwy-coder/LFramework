using System;
using System.Collections.Generic;

namespace Game.Core
{
    public enum GameLanguage
    {
        ZhCN = 0,
        ZhTW = 1,
        En = 2,
        Ko = 3,
    }

    public static class GameLanguageExtensions
    {
        static readonly IReadOnlyList<GameLanguage> Supported = new[]
        {
            GameLanguage.ZhCN,
            GameLanguage.ZhTW,
            GameLanguage.En,
            GameLanguage.Ko,
        };

        public static IReadOnlyList<GameLanguage> GetSupportedLanguages() => Supported;

        public static string ToLanguageCode(this GameLanguage language)
        {
            return language switch
            {
                GameLanguage.ZhCN => "zh-CN",
                GameLanguage.ZhTW => "zh-TW",
                GameLanguage.En => "en",
                GameLanguage.Ko => "ko",
                _ => "zh-CN",
            };
        }

        public static string ToLangColumn(this GameLanguage language)
        {
            return language switch
            {
                GameLanguage.ZhCN => "ZhCn",
                GameLanguage.ZhTW => "ZhTw",
                GameLanguage.En => "En",
                GameLanguage.Ko => "Ko",
                _ => "ZhCn",
            };
        }

        public static bool TryParseLanguageCode(string code, out GameLanguage language)
        {
            language = GameLanguage.ZhCN;
            if (string.IsNullOrEmpty(code))
                return false;

            switch (code.Trim().ToLowerInvariant())
            {
                case "zh-cn":
                case "zh_cn":
                case "zh-hans":
                    language = GameLanguage.ZhCN;
                    return true;
                case "zh-tw":
                case "zh_tw":
                case "zh-hant":
                    language = GameLanguage.ZhTW;
                    return true;
                case "en":
                case "en-us":
                    language = GameLanguage.En;
                    return true;
                case "ko":
                case "ko-kr":
                    language = GameLanguage.Ko;
                    return true;
                default:
                    return false;
            }
        }

        public static bool TryParseLangColumn(string langColumn, out GameLanguage language)
        {
            language = GameLanguage.ZhCN;
            if (string.IsNullOrEmpty(langColumn))
                return false;

            switch (langColumn.Trim().ToLowerInvariant())
            {
                case "zhcn":
                case "zh_cn":
                    language = GameLanguage.ZhCN;
                    return true;
                case "zhtw":
                case "zh_tw":
                    language = GameLanguage.ZhTW;
                    return true;
                case "en":
                    language = GameLanguage.En;
                    return true;
                case "ko":
                    language = GameLanguage.Ko;
                    return true;
                default:
                    return false;
            }
        }

        public static string GetDisplayName(this GameLanguage language)
        {
            return language switch
            {
                GameLanguage.ZhCN => "简体中文",
                GameLanguage.ZhTW => "繁體中文",
                GameLanguage.En => "English",
                GameLanguage.Ko => "한국어",
                _ => language.ToString(),
            };
        }

        public static string ToFontAssetLocation(this GameLanguage language)
        {
            return language switch
            {
                GameLanguage.ZhCN => "NotoSansSC-Bold SDF",
                GameLanguage.ZhTW => "NotoSansTC-Bold SDF",
                GameLanguage.En => "NotoSansSC-Bold SDF",
                GameLanguage.Ko => "NotoSansKR-Bold SDF",
                _ => "NotoSansSC-Bold SDF",
            };
        }
    }
}
