using Game.Logger;
using TMPro;
using UnityEngine;

namespace Game.Core
{
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizeText : MonoBehaviour
    {
        [SerializeField]
        private int _id;

        [SerializeField]
        private bool _applyLanguageFont = true;

        private TMP_Text _tmpText;


        public int Id
        {
            get => _id;
            set => _id = value;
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

        public void SetId(int id, bool refresh = true)
        {
            _id = id;
            if (refresh)
                Refresh();
        }

        public void Refresh()
        {
            if (_tmpText == null)
            {
                GameLogger.LogError($"[L10n] LocalizeText missing TMP_Text component: id={_id}");
                return;
            }

            if (_applyLanguageFont)
                LocalizationManager.Instance.ApplyLanguageFont(_tmpText);

            if (_id <= 0)
                return;

            _tmpText.text = LocalizationManager.Instance.Get(_id);
        }

    }
}
