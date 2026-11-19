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
        private string[] _formatArgs;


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

        public void SetKey(string key, params string[] args)
        {
            _key = key;
            _formatArgs = args.Length == 0 ? null : args;
            if (isActiveAndEnabled)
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

            _tmpText.text = _formatArgs == null || _formatArgs.Length == 0
                ? LocalizationManager.Instance.Get(_key)
                : LocalizationManager.Instance.Get(_key, _formatArgs);
        }

    }
}
