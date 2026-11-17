using Game.Logger;
using TMPro;
using UnityEngine;

namespace Game.Core
{
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizeText : MonoBehaviour
    {
        [SerializeField]
        private string _key;

        [SerializeField]
        private bool _applyLanguageFont = true;

        private TMP_Text _tmpText;


        public string Key
        {
            get => _key;
            set => _key = value;
        }

        private void Awake()
        {
            _tmpText = GetComponent<TMP_Text>();
        }

        private void OnEnable()
        {
            LocalizationManager.Instance?.RegisterLocalizeText(this);

            Refresh();
        }

        private void OnDisable()
        {
            LocalizationManager.Instance?.UnregisterLocalizeText(this);
        }

        public void SetKey(string key, bool refresh = true)
        {
            _key = key;
            if (refresh)
                Refresh();
        }

        public void Refresh()
        {
            if (_tmpText == null)
            {
                GameLogger.LogError($"[L10n] LocalizeText missing TMP_Text component: key={_key}");
                return;
            }

            if (_applyLanguageFont)
                LocalizationManager.Instance.ApplyLanguageFont(_tmpText);

            if (string.IsNullOrEmpty(_key))
                return;

            _tmpText.text = LocalizationManager.Instance.Get(_key);
        }

    }
}
