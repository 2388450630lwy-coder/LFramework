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
        protected override bool UseDefaultAnim => false;

        public ResourceBarRequest ResourceBar { get; private set; }

        public LobbyUIModule(string moduleName) : base(moduleName)
        {
        }

        protected override void OnInit()
        {
            ResourceBar = ResourceBarRequest.ShowWallet(rootGUI.Main);
            _playerAvatar = AddSubModule<PlayerAvatarSubUIModule>(rootGUI.TransPlayerAvatar);
        }

        protected override void OnShow()
        {
            RefreshUI();
            ReturnToLobby();
        }

        protected override void AddShowEventListener()
        {
            rootGUI.BtnCampaign.SetClick(OnClickCampaign);
            rootGUI.BtnChatMessage.SetClick(OnClickChatMessage);
            rootGUI.BtnChestReward.SetClick(OnClickChestReward);
            rootGUI.BtnCrownPass.SetClick(OnClickCrownPass);
            rootGUI.BtnClan.SetClick(OnClickClan);
            rootGUI.BtnFriends.SetClick(OnClickFriends);
            rootGUI.BtnMenu.SetClick(OnClickMenu);
            rootGUI.BtnRanking.SetClick(OnClickRanking);
            rootGUI.BtnStartBattle.SetClick(OnClickStartBattle);
            rootGUI.BtnTask.SetClick(OnClickTask);
            rootGUI.UITabControlBaseMenuTabs.AddPreSelectListener(OnPreSelectTab);
            rootGUI.UITabControlBaseMenuTabs.AddSelectListener(OnTabSelected);
            for (int i = 0; i < rootGUI.UITabControlBaseMenuTabs.TabList.Count; i++)
                rootGUI.UITabControlBaseMenuTabs.TabList[i].AddReclickListener(OnTabReclick);
            RegisterEvent<PlayerDataChangedEvent>(OnPlayerDataChanged);
        }

        protected override void RemoveShowEventListener()
        {
            rootGUI.BtnCampaign.RemoveClick(OnClickCampaign);
            rootGUI.BtnChatMessage.RemoveClick(OnClickChatMessage);
            rootGUI.BtnChestReward.RemoveClick(OnClickChestReward);
            rootGUI.BtnCrownPass.RemoveClick(OnClickCrownPass);
            rootGUI.BtnClan.RemoveClick(OnClickClan);
            rootGUI.BtnFriends.RemoveClick(OnClickFriends);
            rootGUI.BtnMenu.RemoveClick(OnClickMenu);
            rootGUI.BtnRanking.RemoveClick(OnClickRanking);
            rootGUI.BtnStartBattle.RemoveClick(OnClickStartBattle);
            rootGUI.BtnTask.RemoveClick(OnClickTask);
            rootGUI.UITabControlBaseMenuTabs.RemovePreSelectListener(OnPreSelectTab);
            rootGUI.UITabControlBaseMenuTabs.RemoveSelectListener(OnTabSelected);
            for (int i = 0; i < rootGUI.UITabControlBaseMenuTabs.TabList.Count; i++)
                rootGUI.UITabControlBaseMenuTabs.TabList[i].RemoveReclickListener(OnTabReclick);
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
            if (rootGUI == null)
                return;

            RefreshPlayerInfo();
        }

        private void RefreshPlayerInfo()
        {
            rootGUI.TxtPlayerName.SetText(PlayerModel.Instance.Nickname);
            rootGUI.TxtPlayerLevel.SetText("{0}", PlayerModel.Instance.Level);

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
            Transform subRoot = rootGUI.TransSubRoot;
            if (tab == null || subRoot == null)
                return;

            bool isOpened = (MenuTab)tab.Index switch
            {
                MenuTab.Shop => SwitchSubUIModule<ShopUIModule>(UIModuleName.SHOP_MODULE, subRoot) != null,
                MenuTab.Collection => SwitchSubUIModule<CollectionListUIModule>(UIModuleName.COLLECTION_MODULE, subRoot) != null,
                MenuTab.PreBattle => SwitchSubUIModule<EquipmentUIModule>(UIModuleName.EQUIPMENT_MODULE, subRoot) != null,
                MenuTab.Bag => SwitchSubUIModule<BagUIModule>(UIModuleName.BAG_MODULE, subRoot) != null,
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
            rootGUI.UITabControlBaseMenuTabs.UnSelectTab(false);
        }

        private void SetMainContentVisible(bool isVisible)
        {
            rootGUI.Main.gameObject.SetActive(isVisible);
        }

        private void OnClickCampaign()
        {
            ToastHelper.Info("战役功能即将开放");
        }

        private void OnClickChatMessage()
        {
            UIManager.Instance.Open(UIModuleName.CHAT_MODULE);
        }

        private void OnClickChestReward()
        {
            UIManager.Instance.OpenAbove(UIModuleName.POPUP_CHEST_INFO_MODULE);
        }

        private void OnClickCrownPass()
        {
            UIManager.Instance.Open(UIModuleName.PASS_MODULE);
        }

        private void OnClickClan()
        {
            UIManager.Instance.Open(UIModuleName.CLAN_MODULE);
        }

        private void OnClickFriends()
        {
            ToastHelper.Info("好友功能即将开放");
        }

        private void OnClickMenu()
        {
            UIManager.Instance.OpenAbove(UIModuleName.LOBBY_MENU_MODULE);
        }

        private void OnClickRanking()
        {
            UIManager.Instance.Open(UIModuleName.RANKING_MODULE);
        }

        private void OnClickStartBattle()
        {
            UIManager.Instance.Open(UIModuleName.PLAY_STAGE_SELECT_MODULE);
        }

        private void OnClickTask()
        {
            UIManager.Instance.Open(UIModuleName.MISSION_MODULE);
        }
    }
}
