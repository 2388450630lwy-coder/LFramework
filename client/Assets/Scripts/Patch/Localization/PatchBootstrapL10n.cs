using System;
using TMPro;
using UnityEngine;

namespace Patch
{
    internal enum PatchBootstrapLanguage
    {
        ZhCN = 0,
        ZhTW = 1,
        En = 2,
        Ko = 3,
    }

    /// <summary>
    /// Patch AOT 启动期多语言（不依赖 Table 包与 HotPatch LocalizationManager）。
    /// </summary>
    public static class PatchBootstrapL10n
    {
        private const string LogTag = "[PatchL10n]";
        private const string FontResourcePath = "Fonts/Patch SDF";
        private const string PrefKeyLanguage = "Game.Localization.Language";
        private static TMP_FontAsset _cachedFont;

        public static string Get(string key, params object[] args)
        {
            if (string.IsNullOrEmpty(key))
                return string.Empty;

            if (!TryGetTemplate(key, ResolveLanguage(), out string template))
            {
                Debug.LogWarning($"{LogTag} Missing key: {key}");
                template = key;
            }

            if (args.Length == 0)
                return template;

            try
            {
                return string.Format(template, args);
            }
            catch (FormatException ex)
            {
                Debug.LogWarning($"{LogTag} Format failed: {ex.Message}, key={key}, template={template}");
                return template;
            }
        }

        public static void ApplyFonts(TMP_Text text)
        {
            if (text == null)
                return;

            TMP_FontAsset fontAsset = _cachedFont;
            if (fontAsset == null)
            {
                fontAsset = Resources.Load<TMP_FontAsset>(FontResourcePath);
                if (fontAsset == null)
                {
                    Debug.LogWarning($"{LogTag} Patch SDF not found at Resources/{FontResourcePath}");
                    return;
                }

                _cachedFont = fontAsset;
            }

            text.font = fontAsset;
        }

        public static void ReleaseFonts()
        {
            _cachedFont = null;
        }

        private static PatchBootstrapLanguage ResolveLanguage()
        {
            if (PlayerPrefs.HasKey(PrefKeyLanguage))
            {
                int stored = PlayerPrefs.GetInt(PrefKeyLanguage);
                if (Enum.IsDefined(typeof(PatchBootstrapLanguage), stored))
                    return (PatchBootstrapLanguage)stored;
            }

            return Application.systemLanguage switch
            {
                SystemLanguage.ChineseTraditional => PatchBootstrapLanguage.ZhTW,
                SystemLanguage.ChineseSimplified => PatchBootstrapLanguage.ZhCN,
                SystemLanguage.Chinese => PatchBootstrapLanguage.ZhCN,
                SystemLanguage.English => PatchBootstrapLanguage.En,
                SystemLanguage.Korean => PatchBootstrapLanguage.Ko,
                _ => PatchBootstrapLanguage.ZhCN,
            };
        }

        private static bool TryGetTemplate(string key, PatchBootstrapLanguage language, out string template)
        {
            template = null;
            if (!PatchBootstrapL10nTable.TryGet(key, out PatchBootstrapL10nTable.Entry entry))
                return false;

            template = language switch
            {
                PatchBootstrapLanguage.ZhTW => string.IsNullOrEmpty(entry.ZhTw) ? entry.ZhCn : entry.ZhTw,
                PatchBootstrapLanguage.En => string.IsNullOrEmpty(entry.En) ? entry.ZhCn : entry.En,
                PatchBootstrapLanguage.Ko => string.IsNullOrEmpty(entry.Ko) ? entry.ZhCn : entry.Ko,
                _ => entry.ZhCn,
            };

            return !string.IsNullOrEmpty(template);
        }
    }
}
