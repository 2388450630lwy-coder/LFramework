using System;
using System.Linq;
using cfg;
using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Core.UI.Atlas;
using Game.Core.UI.Module;
using Game.GamePlay.Model;
using SuperScrollView;
using UnityEngine;
using UnityEngine.UI;
using UITab = UIComponents.UITab;

namespace Game.GamePlay.UI
{
    public class PlayerProfileSettingsUIModule : BaseUIModule<PlayerProfileSettingsGUI>
    {
        private const string ItemPrefabName = "AppearanceItem";
        private readonly Action<int> _onSelectAppearance;
        private PlayerAvatarSubUIModule _playerAvatar;
        private Item[] _items;
        private Item[] _choices;
        private ItemType _itemType;
        private int _selectedIndex = -1;

        private int EquippedId => _itemType == ItemType.Avatar
            ? PlayerModel.Instance.AvatarId : PlayerModel.Instance.AvatarFrameId;

        private Item SelectedItem => _selectedIndex < 0 ? null : _choices[_selectedIndex];

        protected override bool HasBackMask => true;

        public PlayerProfileSettingsUIModule(string guiName) : base(guiName)
        {
            _onSelectAppearance = SelectAppearance;
        }

        protected override void OnInit()
        {
            _items = ConfigDataManager.Instance.TbItem.DataList
                .Where(item => item.ItemType is ItemType.Avatar or ItemType.AvatarFrame)
                .GroupBy(item => (item.ItemType, item.RelationId))
                .Select(group => group.First())
                .ToArray();

            _playerAvatar = AddSubModule<PlayerAvatarSubUIModule>(_rootGUI.TransPlayerAvatar);
        }

        protected override void OnShow()
        {
            _rootGUI.UITabControlTabs.RefreshTabs(false);
            _rootGUI.UITabControlTabs.SelectTab(0);
            LoadAppearanceAsync().Forget();
        }

        protected override void AddShowEventListener()
        {
            _rootGUI.BtnClose.SetClick(Hide);
            _rootGUI.BtnChoose.SetClick(OnClickChoose);
            _rootGUI.UITabControlTabs.AddSelectListener(OnTabSelected);
            BindModelEvent<PlayerDataChangedEvent>(OnPlayerDataChanged, RefreshCurrentChoices);
        }

        protected override void RemoveShowEventListener()
        {
            _rootGUI.BtnClose.RemoveClick(Hide);
            _rootGUI.BtnChoose.RemoveClick(OnClickChoose);
            _rootGUI.UITabControlTabs.RemoveSelectListener(OnTabSelected);
            UnregisterEvent<PlayerDataChangedEvent>(OnPlayerDataChanged);
        }

        private void OnTabSelected(UITab tab)
        {
            _itemType = tab.Index == 0 ? ItemType.Avatar : ItemType.AvatarFrame;
            _choices = Array.FindAll(_items, item => item.ItemType == _itemType);
            int equippedId = EquippedId;
            _selectedIndex = Array.FindIndex(_choices, item => item.RelationId == equippedId);
            if (_selectedIndex < 0 && _choices.Length > 0)
                _selectedIndex = 0;

            RefreshChoices(true);
        }

        private void SelectAppearance(int index)
        {
            if (index == _selectedIndex)
                return;

            int previousIndex = _selectedIndex;
            _selectedIndex = index;
            UpdateShownItemSelection(previousIndex, false);
            UpdateShownItemSelection(index, true);
            RefreshSelection();
        }

        private void UpdateShownItemSelection(int index, bool isSelected)
        {
            LoopGridViewItem item = _rootGUI.LoopGridViewAppearanceList.GetShownItemByItemIndex(index);
            if (item?.Item is AppearanceItemView view)
                view.SetSelected(isSelected);
        }

        private void OnPlayerDataChanged(PlayerDataChangedEvent change)
        {
            RefreshCurrentChoices();
        }

        private void RefreshCurrentChoices()
        {
            RefreshChoices(shouldResetPosition: false);
        }

        private void OnClickChoose()
        {
            ChooseAsync().Forget();
        }

        private async UniTask LoadAppearanceAsync()
        {
            await PlayerModel.Instance.LoadAsync();
            if (IsShown && !IsDestroyed)
                RefreshSelection();
        }

        private async UniTask ChooseAsync()
        {
            Item item = SelectedItem;
            if (!CanChoose(item))
            {
                RefreshChoices(false);
                return;
            }

            bool isSuccess = await PlayerModel.Instance.SetAppearanceAsync(item.ItemType, item.RelationId);
            if (!IsShown || IsDestroyed)
                return;

            RefreshSelection();
            if (!isSuccess)
                ToastHelper.Info("外观更换失败，请稍后重试");
        }

        private bool CanChoose(Item item)
        {
            return item != null && item.RelationId != EquippedId
                && PlayerModel.Instance.HasPlayer && ItemModel.Instance.HasAppearance(item.ItemType, item.RelationId);
        }

        private void RefreshChoices(bool shouldResetPosition)
        {
            if (!_rootGUI.LoopGridViewAppearanceList.IsListViewInited)
                _rootGUI.LoopGridViewAppearanceList.InitGridView(_choices.Length, OnGetAppearanceItem);
            else
            {
                _rootGUI.LoopGridViewAppearanceList.SetListItemCount(_choices.Length, shouldResetPosition);
                _rootGUI.LoopGridViewAppearanceList.RefreshAllShownItem();
                
                if (shouldResetPosition && _choices.Length > 0)
                    _rootGUI.LoopGridViewAppearanceList.MovePanelToItemByRowColumn(0, 0);
            }

            RefreshSelection();
        }

        private LoopGridViewItem OnGetAppearanceItem(LoopGridView grid, int itemIndex, int row, int column)
        {
            if (itemIndex < 0 || itemIndex >= _choices.Length)
                return null;

            LoopGridViewItem item = grid.GetOrCreateItem<AppearanceItemView>(ItemPrefabName);
            if (item?.Item is not AppearanceItemView view)
                return null;

            Item choice = _choices[itemIndex];
            bool isUnlocked = ItemModel.Instance.HasAppearance(choice.ItemType, choice.RelationId);
            bool isEquipped = choice.RelationId == EquippedId;
            view.SetData(choice, isUnlocked, isEquipped, itemIndex == _selectedIndex, itemIndex, _onSelectAppearance);
            return item;
        }

        private void RefreshSelection()
        {
            Item item = SelectedItem;
            PlayerModel player = PlayerModel.Instance;
            int avatarId = item?.ItemType == ItemType.Avatar ? item.RelationId : player.AvatarId;
            int frameId = item?.ItemType == ItemType.AvatarFrame ? item.RelationId : player.AvatarFrameId;
            _playerAvatar.Show(new PlayerAvatarShowData(PlayerAvatarShowData.OpenTarget.PlayerProfileSettings,
                avatarId, frameId));

            _rootGUI.TxtAppearanceName.gameObject.SetActive(item != null);
            if (item != null)
                _rootGUI.TxtAppearanceName.SetKey(item.NameKey);
        }

        private sealed class AppearanceItemView : LoopListViewItem2.BaseItem
        {
            private Button _button;
            private Image _avatar;
            private Image _frame;
            private GameObject _iconLock;
            private GameObject _iconCheck;
            private GameObject _focus;
            private Action<int> _onSelect;
            private Item _item;
            private int _index;

            protected override void OnInit()
            {
                _button = RectTransform.FindComponent<Button>("Item");
                _avatar = RectTransform.FindComponent<Image>("Item/Avatar/Character");
                _frame = RectTransform.FindComponent<Image>("Item/AvatarFrame/Border");
                _iconLock = RectTransform.Find("Item/IconLock").gameObject;
                _iconCheck = RectTransform.Find("Item/IconCheck").gameObject;
                _focus = RectTransform.Find("Item/Focus").gameObject;
                _button.SetClick(OnClick);
            }

            protected override void OnDispose()
            {
                _button.RemoveClick(OnClick);
            }

            public void SetData(Item item, bool isUnlocked, bool isEquipped, bool isSelected, int index,
                Action<int> onSelect)
            {
                _index = index;
                _onSelect = onSelect;
                if (_item != item)
                {
                    _item = item;
                    var config = ConfigDataManager.Instance;
                    bool isAvatar = item.ItemType == ItemType.Avatar;
                    _avatar.enabled = isAvatar;
                    if (isAvatar)
                        _avatar.SetSprite(config.TbAvatar.GetOrDefault(item.RelationId)?.Icon);

                    int frameId = isAvatar ? GlobalData.DefaultPlayerAvatarFrameId : item.RelationId;
                    _frame.SetSprite(config.TbAvatarFrame.GetOrDefault(frameId)?.Icon);
                }

                _iconLock.SetActive(!isUnlocked);
                _iconCheck.SetActive(isUnlocked && isEquipped);
                SetSelected(isSelected);
            }

            public void SetSelected(bool isSelected)
            {
                _focus.SetActive(isSelected);
            }

            private void OnClick()
            {
                _onSelect?.Invoke(_index);
            }
        }
    }
}
