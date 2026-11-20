using Game.Core;
using Game.Core.UI.Atlas;
using Game.Core.UI.SimpleListView;
using Game.GamePlay.Model;
using TMPro;
using UnityEngine.UI;

namespace Game.GamePlay.UI
{
    internal sealed class ResourceBarItemRenderer : SimpleListView.BaseItemRenderer
    {
        private Image _icon;
        private TMP_Text _balance;
        private Button _addButton;

        protected override void OnInit()
        {
            _icon = Transform.FindComponent<Image>("Icon");
            _balance = Transform.FindComponent<TMP_Text>("Text (TMP)");
            _addButton = Transform.FindComponent<Button>("Button_Add");
            _addButton.onClick.AddListener(OnAddClicked);
        }

        public override void Dispose()
        {
            if (_addButton != null)
                _addButton.onClick.RemoveListener(OnAddClicked);

            base.Dispose();
        }

        public override void Render(object data, int index)
        {
            var (entry, _) = ((ResourceBarEntry, string))data;
            string iconPath = ConfigDataManager.Instance.TbItem.GetOrDefault(entry.ItemId)?.Icon;
            if (!string.IsNullOrEmpty(iconPath))
                _icon.SetSprite(iconPath, OnIconLoaded);

            _addButton.gameObject.SetActive(entry.HasAddButton);
            EventManager.Instance.RegisterEvent<ItemDataChangedEvent>(this, OnItemDataChanged);
            RefreshBalance(entry.ItemId);
        }

        protected override void Reset()
        {
            EventManager.Instance?.UnregisterEvent(this);
            if (_icon == null)
                return;

            _icon.enabled = false;
            _icon.UnLoadSprite();
        }

        private void OnIconLoaded(bool isLoaded)
        {
            if (isLoaded && _icon != null)
                _icon.enabled = true;
        }

        private void OnItemDataChanged(ItemDataChangedEvent evt)
        {
            var (entry, _) = ((ResourceBarEntry, string))Data;
            RefreshBalance(entry.ItemId);
        }

        private void OnAddClicked()
        {
            var (entry, ownerName) = ((ResourceBarEntry, string))Data;
            EventManager.Instance.BroadcastEvent(new ResourceBarAddClickedEvent(ownerName, entry.ItemId));
        }

        private void RefreshBalance(int itemId)
        {
            _balance.text = ItemModel.Instance.GetItemCount(itemId).ToString();
        }
    }
}
