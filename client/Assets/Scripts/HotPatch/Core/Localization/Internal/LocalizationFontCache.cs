using System.Collections.Generic;
using Game.Logger;
using TMPro;

namespace Game.Core.Internal
{
    internal sealed class LocalizationFontCache
    {
        readonly Dictionary<GameLanguage, TMP_FontAsset> _fontsByLanguage = new();
        readonly List<ResHandle> _handles = new();

        public bool IsLoaded => _fontsByLanguage.Count > 0;

        public void EnsureLoaded()
        {
            if (_fontsByLanguage.Count > 0)
                return;

            if (!ResourceManager.TryGetInstance(out ResourceManager resourceManager))
            {
                GameLogger.LogWarning("[L10n] LocalizationFontCache skipped, ResourceManager is not ready.");
                return;
            }

            IReadOnlyList<GameLanguage> supported = GameLanguageExtensions.GetSupportedLanguages();
            var loadedByLocation = new Dictionary<string, TMP_FontAsset>();
            for (int i = 0; i < supported.Count; i++)
            {
                GameLanguage language = supported[i];
                if (_fontsByLanguage.ContainsKey(language))
                    continue;

                string location = language.ToFontAssetLocation();
                if (!loadedByLocation.TryGetValue(location, out TMP_FontAsset fontAsset))
                {
                    ResHandle handle = resourceManager.LoadAssetSync<TMP_FontAsset>(location);
                    if (!handle.IsValid || handle.Asset is not TMP_FontAsset loadedFont)
                    {
                        GameLogger.LogError($"[L10n] Failed to load font. Language={language}, Location={location}");
                        continue;
                    }

                    _handles.Add(handle);
                    fontAsset = loadedFont;
                    loadedByLocation[location] = fontAsset;
                }

                _fontsByLanguage[language] = fontAsset;
            }
        }

        public bool TryGet(GameLanguage language, out TMP_FontAsset fontAsset)
        {
            fontAsset = null;
            EnsureLoaded();
            return _fontsByLanguage.TryGetValue(language, out fontAsset) && fontAsset != null;
        }

        public void Release()
        {
            if (ResourceManager.TryGetInstance(out ResourceManager resourceManager))
            {
                for (int i = 0; i < _handles.Count; i++)
                    resourceManager.Release(_handles[i]);
            }

            _handles.Clear();
            _fontsByLanguage.Clear();
        }
    }
}
