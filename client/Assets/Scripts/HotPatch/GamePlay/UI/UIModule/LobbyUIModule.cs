using Game.Core;
using Game.Core.UI.Module;
using Game.GamePlay.Model;
using UIComponents;
using UnityEngine;

namespace Game.GamePlay.UI
{
    public class LobbyUIModule : BaseUIModule<LobbyGUI>, IResourceBarOwner
    {
        private enum MenuTab
        {
            Shop,
            Collection,
            PreBattle,
            Bag,
            Dungeon,
        }

        private PlayerAvatarSubUIModule _playerAvatar;
        public ResourceBarRequest ResourceBar { get; private set; }

        public LobbyUIModule(string prefabAddress) : base(prefabAddress)
        {
        }

        protected override void OnInit()
        {
            ResourceBar = ResourceBarRequest.ShowWallet(_rootGUI.Main);
            _playerAvatar = AddSubModule<PlayerAvatarSubUIModule>(_rootGUI.TransPlayerAvatar);
        }

        protected override void OnShow()
        {
            RefreshUI();
            ReturnToLobby();
        }

        protected override void AddShowEventListener()
        {
            _rootGUI.BtnCampaign.SetClick(OnClickCampaign);
            _rootGUI.BtnChatMessage.SetClick(OnClickChatMessage);
            _rootGUI.BtnChestReward.SetClick(OnClickChestReward);
            _rootGUI.BtnCrownPass.SetClick(OnClickCrownPass);
            _rootGUI.BtnClan.SetClick(OnClickClan);
            _rootGUI.BtnFriends.SetClick(OnClickFriends);
            _rootGUI.BtnMenu.SetClick(OnClickMenu);
            _rootGUI.BtnRanking.SetClick(OnClickRanking);
            _rootGUI.BtnStartBattle.SetClick(OnClickStartBattle);
            _rootGUI.BtnTask.SetClick(OnClickTask);
            _rootGUI.UITabControlBaseMenuTabs.AddPreSelectListener(OnPreSelectTab);
            _rootGUI.UITabControlBaseMenuTabs.AddSelectListener(OnTabSelected);
            for (int i = 0; i < _rootGUI.UITabControlBaseMenuTabs.TabList.Count; i++)
                _rootGUI.UITabControlBaseMenuTabs.TabList[i].AddReclickListener(OnTabReclick);
            RegisterEvent<PlayerDataChangedEvent>(OnPlayerDataChanged);
        }

        protected override void RemoveShowEventListener()
        {
            _rootGUI.BtnCampaign.RemoveClick(OnClickCampaign);
            _rootGUI.BtnChatMessage.RemoveClick(OnClickChatMessage);
            _rootGUI.BtnChestReward.RemoveClick(OnClickChestReward);
            _rootGUI.BtnCrownPass.RemoveClick(OnClickCrownPass);
            _rootGUI.BtnClan.RemoveClick(OnClickClan);
            _rootGUI.BtnFriends.RemoveClick(OnClickFriends);
            _rootGUI.BtnMenu.RemoveClick(OnClickMenu);
            _rootGUI.BtnRanking.RemoveClick(OnClickRanking);
            _rootGUI.BtnStartBattle.RemoveClick(OnClickStartBattle);
            _rootGUI.BtnTask.RemoveClick(OnClickTask);
            _rootGUI.UITabControlBaseMenuTabs.RemovePreSelectListener(OnPreSelectTab);
            _rootGUI.UITabControlBaseMenuTabs.RemoveSelectListener(OnTabSelected);
            for (int i = 0; i < _rootGUI.UITabControlBaseMenuTabs.TabList.Count; i++)
                _rootGUI.UITabControlBaseMenuTabs.TabList[i].RemoveReclickListener(OnTabReclick);
            UnregisterEvent<PlayerDataChangedEvent>(OnPlayerDataChanged);
        }

        protected override void OnHide()
        {
            ReturnToLobby();
        }

        protected override void OnDispose()
        {
        }

        private void OnPlayerDataChanged(PlayerDataChangedEvent change)
        {
            RefreshPlayerInfo();
        }

        private void RefreshUI()
        {
            if (_rootGUI == null)
                return;

            RefreshPlayerInfo();
        }

        private void RefreshPlayerInfo()
        {
            _rootGUI.TxtPlayerName.SetText(PlayerModel.Instance.Nickname);
            _rootGUI.TxtPlayerLevel.SetText("{0}", PlayerModel.Instance.Level);

            _playerAvatar.Show(new PlayerAvatarShowData(PlayerAvatarShowData.OpenTarget.PlayerProfile, 
                PlayerModel.Instance.AvatarId, PlayerModel.Instance.AvatarFrameId));
        }

        private void CloseSubPage()
        {
            HideSingleSubModule();
            SetMainContentVisible(true);
        }

        private bool OnPreSelectTab(UITab tab)
        {
            if (tab != null && (MenuTab)tab.Index == MenuTab.Dungeon)
            {
                ToastHelper.Info("副本功能即将开放");
                return false;
            }

            return true;
        }

        private void OnTabSelected(UITab tab)
        {
            Transform subRoot = _rootGUI.TransSubRoot;
            if (tab == null || subRoot == null)
                return;

            bool isOpened = (MenuTab)tab.Index switch
            {
                MenuTab.Shop => SwitchSubModule<ShopUIModule>(UIModuleName.SHOP_MODULE, subRoot) != null,
                MenuTab.Collection => SwitchSubModule<CollectionListUIModule>(UIModuleName.COLLECTION_MODULE, subRoot) != null,
                MenuTab.PreBattle => SwitchSubModule<EquipmentUIModule>(UIModuleName.EQUIPMENT_MODULE, subRoot) != null,
                MenuTab.Bag => SwitchSubModule<BagUIModule>(UIModuleName.BAG_MODULE, subRoot) != null,
                _ => false,
            };
            
            if (!isOpened)
                return;

            SetMainContentVisible(false);
        }

        private void OnTabReclick(UITab tab)
        {
            ReturnToLobby();
        }

        private void ReturnToLobby()
        {
            CloseSubPage();
            _rootGUI.UITabControlBaseMenuTabs.UnSelectTab(false);
        }

        private void SetMainContentVisible(bool isVisible)
        {
            _rootGUI.Main.gameObject.SetActive(isVisible);
        }

        private void OnClickCampaign()
        {
            ToastHelper.Info("战役功能即将开放");
        }

        private void OnClickChatMessage()
        {
            UIManager.Instance.Navigate(UIModuleName.CHAT_MODULE);
        }

        private void OnClickChestReward()
        {
            UIManager.Instance.Navigate(UIModuleName.POPUP_CHEST_INFO_MODULE);
        }

        private void OnClickCrownPass()
        {
            UIManager.Instance.Navigate(UIModuleName.PASS_MODULE);
        }

        private void OnClickClan()
        {
            UIManager.Instance.Navigate(UIModuleName.CLAN_MODULE);
        }

        private void OnClickFriends()
        {
            ToastHelper.Info("好友功能即将开放");
        }

        private void OnClickMenu()
        {
            UIManager.Instance.Navigate(UIModuleName.LOBBY_MENU_MODULE);
        }

        private void OnClickRanking()
        {
            UIManager.Instance.Navigate(UIModuleName.RANKING_MODULE);
        }

        private void OnClickStartBattle()
        {
            UIManager.Instance.Navigate(UIModuleName.PLAY_STAGE_SELECT_MODULE);
        }

        private void OnClickTask()
        {
            UIManager.Instance.Navigate(UIModuleName.MISSION_MODULE);
        }
    }
}
