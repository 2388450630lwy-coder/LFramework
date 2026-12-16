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
    public class ItemDetailUIModule : BaseUIModule<ItemDetailGUI>, IShowHandler<int>
    {
        private int _itemId;

        protected override bool HasBackMask => true;

        public ItemDetailUIModule(string guiName) : base(guiName)
        {
        }

        void IShowHandler<int>.OnShowData(int itemId)
        {
            _itemId = itemId;
        }

        protected override void OnShow()
        {
            RefreshItem();
        }

        protected override void OnReShow()
        {
            RefreshItem();
        }

        protected override void OnResume()
        {
            RefreshOwnedCount();
        }

        protected override void AddShowEventListener()
        {
            _rootGUI.BtnClose.SetClick(Hide);
            _rootGUI.SimpleListViewAcquirePaths.SetSelectChangedListener(OnAcquirePathSelected);
            RegisterEvent<ItemDataChangedEvent>(OnItemDataChanged);
        }

        protected override void RemoveShowEventListener()
        {
            _rootGUI.BtnClose.RemoveClick(Hide);
            _rootGUI.SimpleListViewAcquirePaths.OnSelectChanged.RemoveListener(OnAcquirePathSelected);
            UnregisterEvent<ItemDataChangedEvent>(OnItemDataChanged);
        }

        private void RefreshItem()
        {
            Item item = ConfigDataManager.Instance.TbItem.GetOrDefault(_itemId);
            if (item == null)
            {
                GameLogger.LogWarning($"ItemDetailUIModule.RefreshItem failed, item not found. ItemId={_itemId}", LogChannel.UI);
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
            long count = ItemModel.Instance.GetItemCount(_itemId);
            _rootGUI.TxtOwned.SetKey(LocalizationKey.UiItemDetailOwned, count.ToString());
        }

        private void OnAcquirePathSelected(int index)
        {
            Item item = ConfigDataManager.Instance.TbItem.GetOrDefault(_itemId);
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
