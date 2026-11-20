using Game.Core;
using Game.Core.UI.Atlas;
using Game.Core.UI.SimpleListView;
using Game.GamePlay.Model;
using TMPro;
using UnityEngine.UI;

namespace Game.GamePlay.UI
{
    internal sealed class ResourceBarItemRenderer
        : SimpleListView.ItemRenderer<(ResourceBarEntry Entry, string OwnerName)>
    {
        private Image _imgIcon;
        private TMP_Text _txtCount;
        private Button _btnAdd;

        protected override void OnInit()
        {
            _imgIcon = Transform.FindComponent<Image>("Icon");
            _txtCount = Transform.FindComponent<TMP_Text>("Count");
            _btnAdd = Transform.FindComponent<Button>("Button_Add");
            _btnAdd.onClick.AddListener(OnAddClicked);
        }

        public override void Dispose()
        {
            if (_btnAdd != null)
                _btnAdd.onClick.RemoveListener(OnAddClicked);

            base.Dispose();
        }

        public override void Render((ResourceBarEntry Entry, string OwnerName) data, int index)
        {
            ResourceBarEntry entry = data.Entry;
            string iconPath = ConfigDataManager.Instance.TbItem.GetOrDefault(entry.ItemId)?.Icon;
            if (!string.IsNullOrEmpty(iconPath))
                _imgIcon.SetSprite(iconPath, OnIconLoaded);

            _btnAdd.gameObject.SetActive(entry.HasAddButton);
            EventManager.Instance.RegisterEvent<ItemDataChangedEvent>(this, OnItemDataChanged);
            RefreshCount(entry.ItemId);
        }

        protected override void Reset()
        {
            EventManager.Instance?.UnregisterEvent(this);
            if (_imgIcon == null)
                return;

            _imgIcon.enabled = false;
            _imgIcon.UnLoadSprite();
        }

        private void OnIconLoaded(bool isLoaded)
        {
            if (isLoaded && _imgIcon != null)
                _imgIcon.enabled = true;
        }

        private void OnItemDataChanged(ItemDataChangedEvent evt)
        {
            RefreshCount(ItemData.Entry.ItemId);
        }

        private void OnAddClicked()
        {
            var click = new ResourceBarAddClickedEvent(ItemData.OwnerName, ItemData.Entry.ItemId);
            EventManager.Instance.BroadcastEvent(click);
        }

        private void RefreshCount(int itemId)
        {
            _txtCount.text = ItemModel.Instance.GetItemCount(itemId).ToString();
        }
    }
}
