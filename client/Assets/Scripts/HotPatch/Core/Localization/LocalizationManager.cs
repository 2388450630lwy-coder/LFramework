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

        private int _missingKeyWarningCount;

        public bool IsReady => TryGetTable(out _);

        public GameLanguage CurrentLanguage => _languageStore.CurrentLanguage;

        public string CurrentLanguageCode => _languageStore.CurrentLanguage.ToLanguageCode();

        public IReadOnlyList<GameLanguage> SupportedLanguages => GameLanguageExtensions.GetSupportedLanguages();

        protected override void OnInit()
        {
            _languageStore.Load();

            EventManager.Instance?.RegisterEvent<LanguageChangedEvent>(this, OnLanguageChanged);
        }

        protected override void OnUpdate()
        {
        }

        protected override void OnRelease()
        {
            EventManager.Instance?.UnregisterEvent(this);

            _localizeTexts.Clear();
            _fontCache.Release();
        }

        public void Load(Action onComplete)
        {
            if (ConfigDataManager.Instance == null || !ConfigDataManager.Instance.IsLoaded)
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

        public string Get(string key)
        {
            if (string.IsNullOrEmpty(key))
                return string.Empty;

            if (!TryGetTable(out TbLocalization table))
            {
                GameLogger.LogWarning($"[L10n] Not ready, return key: {key}");
                return key;
            }

            if (LocalizationTableReader.TryResolve(table, key, _languageStore.CurrentLanguage, out string value))
                return value;

            _missingKeyWarningCount++;
            GameLogger.LogWarning($"[L10n] Missing key: {key}");
            return key;
        }

        public string Get(string key, params object[] args)
        {
            return LocalizationFormatter.Format(Get(key), args);
        }

        public string Get(string key, IReadOnlyDictionary<string, object> namedArgs)
        {
            return LocalizationFormatter.FormatNamed(Get(key), namedArgs);
        }

        public bool TryGet(string key, out string value)
        {
            if (string.IsNullOrEmpty(key))
            {
                value = string.Empty;
                return false;
            }

            if (!TryGetTable(out TbLocalization table))
            {
                value = key;
                return false;
            }

            if (LocalizationTableReader.TryResolve(table, key, _languageStore.CurrentLanguage, out value))
                return true;

            value = key;
            return false;
        }

        public bool ContainsKey(string key)
        {
            return TryGetTable(out TbLocalization table) && LocalizationTableReader.ContainsKey(table, key);
        }

        public void SetLanguage(GameLanguage language)
        {
            if (_languageStore.CurrentLanguage == language)
                return;

            GameLanguage previous = _languageStore.CurrentLanguage;
            _languageStore.Save(language);

            EventManager.Instance.BroadcastEvent(new LanguageChangedEvent(previous, language));
            EventManager.Instance.BroadcastEvent(GameEventId.LanguageChanged);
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
                MissingKeyWarningCount = _missingKeyWarningCount,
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
            if (ConfigDataManager.Instance == null || !ConfigDataManager.Instance.IsLoaded)
                return false;

            table = ConfigDataManager.Instance.TbLocalization;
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

    }
}
