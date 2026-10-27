using System;
using System.Collections.Generic;
using cfg;
using Game.Core.Internal;
using Game.Logger;
using TMPro;

namespace Game.Core
{
    public sealed class LocalizationManager : GameSingleObject<LocalizationManager>
    {
        private readonly LocalizationLanguageStore _languageStore = new();
        private readonly LocalizationFontCache _fontCache = new();
        private readonly List<LocalizeText> _localizeTexts = new();

        private int _missingIdWarningCount;

        public bool IsReady => TryGetTable(out _);

        public GameLanguage CurrentLanguage => _languageStore.CurrentLanguage;

        public string CurrentLanguageCode => _languageStore.CurrentLanguage.ToLanguageCode();

        public IReadOnlyList<GameLanguage> SupportedLanguages => GameLanguageExtensions.GetSupportedLanguages();

        protected override void OnInit()
        {
            _languageStore.Load();

            if (!EventManager.TryGetInstance(out EventManager eventManager))
                return;

            eventManager.RegisterEvent<LanguageChangedEvent>(this, OnLanguageChanged);
        }

        protected override void OnUpdate()
        {
        }

        protected override void OnRelease()
        {
            if (EventManager.TryGetInstance(out EventManager eventManager))
                eventManager.UnregisterEvent(this);

            _localizeTexts.Clear();
            _fontCache.Release();
        }

        public void Load(Action onComplete)
        {
            if (!ConfigDataManager.TryGetInstance(out ConfigDataManager configManager) || !configManager.IsLoaded)
            {
                GameLogger.LogError("LocalizationManager.Load failed, ConfigDataManager is not loaded.");
                onComplete?.Invoke();
                return;
            }

            if (!TryGetTable(out _))
            {
                GameLogger.LogError("LocalizationManager.Load failed, TbLocalization is not available.");
                onComplete?.Invoke();
                return;
            }

            _fontCache.EnsureLoaded();
            RefreshAllLocalizeTexts();
            onComplete?.Invoke();
        }

        public bool TryGetLanguageFont(out TMP_FontAsset fontAsset)
        {
            return _fontCache.TryGet(_languageStore.CurrentLanguage, out fontAsset);
        }

        public bool TryGetLanguageFont(GameLanguage language, out TMP_FontAsset fontAsset)
        {
            return _fontCache.TryGet(language, out fontAsset);
        }

        public void ApplyLanguageFont(TMP_Text tmpText)
        {
            if (tmpText == null)
                return;

            if (!TryGetLanguageFont(out TMP_FontAsset fontAsset))
                return;

            if (tmpText.font != fontAsset)
                tmpText.font = fontAsset;
        }

        public string Get(int id)
        {
            if (id <= 0)
                return string.Empty;

            if (!TryGetTable(out TbLocalization table))
            {
                GameLogger.LogWarning($"[L10n] Not ready, return id: {id}");
                return FormatMissingId(id);
            }

            if (LocalizationTableReader.TryResolve(table, id, _languageStore.CurrentLanguage, out string value))
                return value;

            _missingIdWarningCount++;
            GameLogger.LogWarning($"[L10n] Missing id: {id}");
            return FormatMissingId(id);
        }

        public string Get(int id, params object[] args)
        {
            return LocalizationFormatter.Format(Get(id), args);
        }

        public string Get(int id, IReadOnlyDictionary<string, object> namedArgs)
        {
            return LocalizationFormatter.FormatNamed(Get(id), namedArgs);
        }

        public bool TryGet(int id, out string value)
        {
            if (id <= 0)
            {
                value = string.Empty;
                return false;
            }

            if (!TryGetTable(out TbLocalization table))
            {
                value = FormatMissingId(id);
                return false;
            }

            if (LocalizationTableReader.TryResolve(table, id, _languageStore.CurrentLanguage, out value))
                return true;

            value = FormatMissingId(id);
            return false;
        }

        public bool ContainsId(int id)
        {
            return id > 0 && TryGetTable(out TbLocalization table) && LocalizationTableReader.ContainsId(table, id);
        }

        public void SetLanguage(GameLanguage language)
        {
            if (_languageStore.CurrentLanguage == language)
                return;

            GameLanguage previous = _languageStore.CurrentLanguage;
            _languageStore.Save(language);

            if (!EventManager.TryGetInstance(out EventManager eventManager))
                return;

            eventManager.BroadcastEvent(new LanguageChangedEvent(previous, language));
            eventManager.BroadcastEvent(GameEventId.LanguageChanged);
        }

        public void SetLanguage(string languageCode)
        {
            if (!GameLanguageExtensions.TryParseLanguageCode(languageCode, out GameLanguage language))
            {
                GameLogger.LogError($"[L10n] Invalid language code: {languageCode}");
                return;
            }

            SetLanguage(language);
        }

        public void SetSdkLanguageProvider(ISdkLanguageProvider provider)
        {
            _languageStore.SetSdkLanguageProvider(provider);
        }

        public LocalizationDebugSnapshot GetDebugSnapshot()
        {
            PruneLocalizeTexts();
            TryGetTable(out TbLocalization table);

            return new LocalizationDebugSnapshot
            {
                IsReady = table != null,
                CurrentLanguage = _languageStore.CurrentLanguage,
                CurrentLanguageCode = CurrentLanguageCode,
                ExportCodeCount = LocalizationTableReader.GetExportCodeCount(table),
                RowCount = LocalizationTableReader.GetRowCount(table),
                RegisteredLocalizeTextCount = _localizeTexts.Count,
                MissingIdWarningCount = _missingIdWarningCount,
            };
        }

        internal void RegisterLocalizeText(LocalizeText localizeText)
        {
            if (localizeText == null || _localizeTexts.Contains(localizeText))
                return;

            _localizeTexts.Add(localizeText);
        }

        internal void UnregisterLocalizeText(LocalizeText localizeText)
        {
            if (localizeText == null)
                return;

            _localizeTexts.Remove(localizeText);
        }

        private void OnLanguageChanged(LanguageChangedEvent _)
        {
            RefreshAllLocalizeTexts();
        }

        private bool TryGetTable(out TbLocalization table)
        {
            table = null;
            if (!ConfigDataManager.TryGetInstance(out ConfigDataManager configDataManager) || !configDataManager.IsLoaded)
                return false;

            table = configDataManager.TbLocalization;
            return table != null;
        }

        private void RefreshAllLocalizeTexts()
        {
            PruneLocalizeTexts();
            for (int i = 0; i < _localizeTexts.Count; i++)
            {
                LocalizeText localizeText = _localizeTexts[i];
                if (localizeText != null)
                    localizeText.Refresh();
            }
        }

        private void PruneLocalizeTexts()
        {
            for (int i = _localizeTexts.Count - 1; i >= 0; i--)
            {
                if (_localizeTexts[i] == null)
                    _localizeTexts.RemoveAt(i);
            }
        }

        private static string FormatMissingId(int id)
        {
            return $"#{id}";
        }
    }
}
