using System.Collections.Generic;
using Game.Core;
using Game.Core.UI.Module;
using Game.Core.UI.SimpleListView;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.GamePlay.UI
{
    public class LanguageUIModule : BaseUIModule<LanguageGUI>
    {
        public LanguageUIModule(string moduleName) : base(moduleName)
        {
        }

        protected override void OnInit()
        {
            rootGUI.SimpleListViewItemGroup.SetListRenderer<LanguageItemRenderer>();
        }

        protected override void AddInitEventListener()
        {
            rootGUI.BtnClose.SetClick(Hide);
            rootGUI.SimpleListViewItemGroup.SetSelectChangedListener(OnLanguageSelectChanged);
        }

        protected override void RemoveInitEventListener()
        {
            rootGUI.BtnClose.RemoveClick(Hide);
            rootGUI.SimpleListViewItemGroup.OnSelectChanged.RemoveListener(OnLanguageSelectChanged);
        }

        protected override void OnShow()
        {
            RefreshList(LocalizationManager.Instance.CurrentLanguage);
        }

        protected override void AddShowEventListener()
        {
            RegisterEvent<LanguageChangedEvent>(OnLanguageChanged);
        }

        protected override void RemoveShowEventListener()
        {
            UnregisterEvent<LanguageChangedEvent>(OnLanguageChanged);
        }

        protected override void OnHide()
        {
        }

        protected override void OnDispose()
        {
        }

        private void OnLanguageSelectChanged(int index, SimpleListView.BaseItemRenderer renderer)
        {
            if (renderer?.Data is not GameLanguage language)
                return;

            LocalizationManager.Instance.SetLanguage(language);
        }

        private void OnLanguageChanged(LanguageChangedEvent change)
        {
            RefreshList(change.CurrentLanguage);
        }

        private void RefreshList(GameLanguage current)
        {
            IReadOnlyList<GameLanguage> languages = LocalizationManager.Instance.SupportedLanguages;
            rootGUI.SimpleListViewItemGroup.SetListDataSource(new List<GameLanguage>(languages));

            int selectedIndex = 0;
            for (int index = 0; index < languages.Count; index++)
            {
                if (languages[index] != current)
                    continue;

                selectedIndex = index;
                break;
            }

            rootGUI.SimpleListViewItemGroup.SelectIndexWithoutNotification(selectedIndex);
        }

        private sealed class LanguageItemRenderer : SimpleListView.BaseItemRenderer
        {
            private GameObject _selected;
            private GameObject _normal;
            private TextMeshProUGUI _selectedLabel;
            private TextMeshProUGUI _normalLabel;

            protected override void OnInit()
            {
                _selected = Transform.FindGameObject("Selected");
                _normal = Transform.FindGameObject("Normal");
                _selectedLabel = Transform.FindComponent<TextMeshProUGUI>("Selected/Label");
                _normalLabel = Transform.FindComponent<TextMeshProUGUI>("Normal/Label");
                Transform.FindComponent<Button>("Selected").SetClick(OnClick);
                Transform.FindComponent<Button>("Normal").SetClick(OnClick);
            }

            public override void Render(object data, int index)
            {
                ApplyDisplay();
            }

            protected override void OnSelectedChanged(bool isSelected)
            {
                _selected.SetSelfActive(isSelected);
                _normal.SetSelfActive(!isSelected);
                ApplyDisplay();
            }

            private void OnClick()
            {
                DoSelect();
            }

            private void ApplyDisplay()
            {
                if (Data is not GameLanguage language)
                    return;

                string displayName = language.GetDisplayName();
                if (LocalizationManager.Instance.TryGetLanguageFont(language, out TMP_FontAsset fontAsset))
                {
                    _selectedLabel.font = fontAsset;
                    _normalLabel.font = fontAsset;
                }

                _selectedLabel.SetText(displayName);
                _normalLabel.SetText(displayName);
            }
        }
    }
}
