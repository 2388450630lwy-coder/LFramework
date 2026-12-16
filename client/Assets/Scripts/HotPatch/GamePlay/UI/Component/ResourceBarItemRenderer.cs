using Game.Core;
using Game.Core.UI.Atlas;
using Game.Core.UI.SimpleListView;
using Game.GamePlay.Model;
using TMPro;
using UnityEngine.UI;

namespace Game.GamePlay.UI
{
    internal sealed class ResourceBarItemRenderer : SimpleListView.ItemRenderer<ResourceBarEntry>
    {
        private Image _imgIcon;
        private Button _btnItem;
        private TMP_Text _txtCount;
        private Button _btnAdd;

        protected override void OnInit()
        {
            _imgIcon = Transform.FindComponent<Image>("Icon");
            _imgIcon.enabled = false;
            _btnItem = Transform.FindComponent<Button>("Icon");
            _txtCount = Transform.FindComponent<TMP_Text>("Count");
            _btnAdd = Transform.FindComponent<Button>("Button_Add");
            _btnAdd.onClick.AddListener(OnAddClicked);
            _btnItem.SetClick(OnItemClick);
        }

        protected override void OnDispose()
        {
            _btnAdd.RemoveClick(OnAddClicked);
            _btnItem.RemoveClick(OnItemClick);
        }

        protected override void OnRender(ResourceBarEntry entry, int index)
        {
            string iconPath = ConfigDataManager.Instance.TbItem.GetOrDefault(entry.ItemId)?.Icon;
            if (!string.IsNullOrEmpty(iconPath))
                _imgIcon.SetSprite(iconPath, OnIconLoaded);

            EventManager.Instance.RegisterEvent<ItemDataChangedEvent>(this, OnItemDataChanged);
            RefreshCount(entry.ItemId);
        }

        protected override void OnRelease()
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
            RefreshCount(ItemData.ItemId);
        }

        private void OnAddClicked()
        {

        }

        private void OnItemClick()
        {
            EventManager.Instance.BroadcastEvent(new ResourceBarItemClickedEvent(ItemData.ItemId));
        }

        private void RefreshCount(int itemId)
        {
            _txtCount.text = ItemModel.Instance.GetItemCount(itemId).ToString();
        }
    }

    internal readonly struct ResourceBarItemClickedEvent
    {
        public int ItemId { get; }

        public ResourceBarItemClickedEvent(int itemId)
        {
            ItemId = itemId;
        }
    }
}
