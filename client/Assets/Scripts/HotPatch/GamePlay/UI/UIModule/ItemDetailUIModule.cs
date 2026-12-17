using cfg;
using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Core.UI.Module;
using Game.Core.UI.SimpleListView;
using Game.GamePlay.Model;
using Game.Logger;
using UnityEngine.UI;
using LogChannel = Game.Logger.Channel;

namespace Game.GamePlay.UI
{
    public sealed class ItemDetailData : IUIData
    {
        public int ItemId { get; }

        public ItemDetailData(int itemId)
        {
            ItemId = itemId;
        }
    }

    public class ItemDetailUIModule : BaseUIModule<ItemDetailGUI>
    {
        private ItemDetailData Data => (ItemDetailData)UIData;

        protected override bool HasBackMask => true;

        public ItemDetailUIModule(string guiName) : base(guiName)
        {
        }

        public override bool TryEnter(IUIData data)
        {
            return data is ItemDetailData;
        }

        protected override void OnShow()
        {
            RefreshItem();
        }

        protected override void AddShowEventListener()
        {
            _rootGUI.BtnClose.SetClick(Hide);
            _rootGUI.SimpleListViewAcquirePaths.SetSelectChangedListener(OnAcquirePathSelected);
            BindModelEvent<ItemDataChangedEvent>(OnItemDataChanged, RefreshOwnedCount);
        }

        protected override void RemoveShowEventListener()
        {
            _rootGUI.BtnClose.RemoveClick(Hide);
            _rootGUI.SimpleListViewAcquirePaths.OnSelectChanged.RemoveListener(OnAcquirePathSelected);
            UnregisterEvent<ItemDataChangedEvent>(OnItemDataChanged);
        }

        private void RefreshItem()
        {
            Item item = ConfigDataManager.Instance.TbItem.GetOrDefault(Data.ItemId);
            if (item == null)
            {
                GameLogger.LogWarning($"ItemDetailUIModule.RefreshItem failed, item not found. ItemId={Data.ItemId}", LogChannel.UI);
                return;
            }

            _rootGUI.TxtItemName.SetKey(item.NameKey);
            _rootGUI.TxtDescription.SetKey(item.DescKey);
            _rootGUI.ItemDisplayItem.SetItem(item);
            RefreshOwnedCount();

            _rootGUI.ObjAcquire.SetActive(item.AcquireJumpIds.Count > 0);
            _rootGUI.SimpleListViewAcquirePaths.SetListDataSource<AcquirePathRenderer, int>(item.AcquireJumpIds);
        }

        private void OnItemDataChanged(ItemDataChangedEvent evt)
        {
            RefreshOwnedCount();
        }

        private void RefreshOwnedCount()
        {
            long count = ItemModel.Instance.GetItemCount(Data.ItemId);
            _rootGUI.TxtOwned.SetKey(LocalizationKey.UiItemDetailOwned, count.ToString());
        }

        private void OnAcquirePathSelected(int index)
        {
            Item item = ConfigDataManager.Instance.TbItem.GetOrDefault(Data.ItemId);
            if (item == null)
                return;

            var jumpId = item.AcquireJumpIds[index];
            JumpCtrl.Instance.TryJumpAsync(jumpId).Forget();
        }

        private sealed class AcquirePathRenderer : SimpleListView.ItemRenderer<int>
        {
            private LocalizeText _name;
            private Button _go;

            protected override void OnInit()
            {
                _name = Transform.FindComponent<LocalizeText>("PathName");
                _go = Transform.FindComponent<Button>("Go");
                _go.SetClick(OnGoClicked);
            }

            protected override void OnRender(int jumpId, int index)
            {
                string pathKey = ConfigDataManager.Instance.TbJump.GetOrDefault(jumpId)?.AcquirePathKey;
                _name.SetKey(pathKey ?? LocalizationKey.UiItemDetailAcquire);
            }

            protected override void OnDispose()
            {
                _go.RemoveClick(OnGoClicked);
            }

            private void OnGoClicked()
            {
                DoSelect(shouldIgnoreSelected: true);
            }
        }
    }
}
