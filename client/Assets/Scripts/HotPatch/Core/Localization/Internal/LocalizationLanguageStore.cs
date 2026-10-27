using Game.Logger;
using UnityEngine;

namespace Game.Core.Internal
{
    internal sealed class LocalizationLanguageStore
    {
        private const string PrefKeyLanguage = "Game.Localization.Language";

        ISdkLanguageProvider _sdkLanguageProvider;
        GameLanguage _currentLanguage = GameLanguage.ZhCN;

        public GameLanguage CurrentLanguage => _currentLanguage;

        public void SetSdkLanguageProvider(ISdkLanguageProvider provider)
        {
            _sdkLanguageProvider = provider;
        }

        public void Load()
        {
            if (PlayerPrefs.HasKey(PrefKeyLanguage))
            {
                int stored = PlayerPrefs.GetInt(PrefKeyLanguage, (int)GameLanguage.ZhCN);
                if (System.Enum.IsDefined(typeof(GameLanguage), stored))
                {
                    _currentLanguage = (GameLanguage)stored;
                    return;
                }

                GameLogger.LogWarning($"[L10n] Invalid stored language: {stored}, fallback to ZhCN.");
            }

            if (_sdkLanguageProvider != null && _sdkLanguageProvider.TryGetRecommendedLanguage(out GameLanguage sdkLanguage))
            {
                _currentLanguage = sdkLanguage;
                return;
            }

            _currentLanguage = GameLanguage.ZhCN;
        }

        public void Save(GameLanguage language)
        {
            _currentLanguage = language;
            PlayerPrefs.SetInt(PrefKeyLanguage, (int)language);
            PlayerPrefs.Save();
        }
    }
}
