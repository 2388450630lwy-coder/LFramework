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
            if (LocalizationManager.TryGetInstance(out LocalizationManager manager))
                manager.RegisterLocalizeText(this);

            Refresh();
        }

        private void OnDisable()
        {
            if (LocalizationManager.TryGetInstance(out LocalizationManager manager))
                manager.UnregisterLocalizeText(this);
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

            if (!LocalizationManager.TryGetInstance(out LocalizationManager manager))
                return;

            if (_applyLanguageFont)
                manager.ApplyLanguageFont(_tmpText);

            if (_id <= 0)
                return;

            _tmpText.text = manager.Get(_id);
        }

    }
}
