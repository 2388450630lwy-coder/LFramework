using Cysharp.Threading.Tasks;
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
        private int _shownTabIndex = -1;
        public ResourceBarRequest ResourceBar { get; private set; }

        public LobbyUIModule(string guiName) : base(guiName)
        {
        }

        protected override void OnInit()
        {
            ResourceBar = ResourceBarRequest.ShowWallet(_rootGUI.Main);
            _playerAvatar = AddSubModule<PlayerAvatarSubUIModule>(_rootGUI.TransPlayerAvatar);
        }

        protected override void OnShow()
        {
            RefreshPlayerInfo();
            ReturnToLobby();
        }

        protected override void OnResume()
        {
            RefreshPlayerInfo();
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
            _rootGUI.UITabControlBaseMenuTabs.RemoveSelectListener(OnTabSelected);
            for (int i = 0; i < _rootGUI.UITabControlBaseMenuTabs.TabList.Count; i++)
                _rootGUI.UITabControlBaseMenuTabs.TabList[i].RemoveReclickListener(OnTabReclick);
            UnregisterEvent<PlayerDataChangedEvent>(OnPlayerDataChanged);
        }

        protected override void OnHide()
        {
            ReturnToLobby();
        }

        private void OnPlayerDataChanged(PlayerDataChangedEvent change)
        {
            RefreshPlayerInfo();
        }

        private void RefreshPlayerInfo()
        {
            _rootGUI.TxtPlayerName.SetText(PlayerModel.Instance.Nickname);
            _rootGUI.TxtPlayerLevel.SetText("{0}", PlayerModel.Instance.Level);

            _playerAvatar.Show(new PlayerAvatarShowData(PlayerAvatarShowData.OpenTarget.PlayerProfile, 
                PlayerModel.Instance.AvatarId, PlayerModel.Instance.AvatarFrameId));
        }

        public override bool TryHandleBack()
        {
            if (_rootGUI.UITabControlBaseMenuTabs.CurTabIdx < 0)
                return false;

            ReturnToLobby();
            return true;
        }

        private void OnTabSelected(UITab tab)
        {
            if (tab != null)
                SelectTabAsync(tab.Index).Forget();
        }

        private async UniTask SelectTabAsync(int index)
        {
            Transform root = _rootGUI.TransSubRoot;
            SwitchResult result = await ((MenuTab)index switch
            {
                MenuTab.Shop => SwitchSubModuleAsync<ShopUIModule>(UIModuleName.SHOP_MODULE, root),
                MenuTab.Collection => SwitchSubModuleAsync<CollectionListUIModule>(UIModuleName.COLLECTION_MODULE, root),
                MenuTab.PreBattle => SwitchSubModuleAsync<EquipmentUIModule>(UIModuleName.EQUIPMENT_MODULE, root),
                MenuTab.Bag => SwitchSubModuleAsync<BagUIModule>(UIModuleName.BAG_MODULE, root),
                MenuTab.Dungeon => SwitchSubModuleAsync<DungeonUIModule>(UIModuleName.DUNGEON_MODULE, root),
                _ => UniTask.FromResult(SwitchResult.Failed),
            });

            if (result == SwitchResult.Superseded)
                return;

            if (result == SwitchResult.Failed)
            {
                if (_shownTabIndex < 0)
                    _rootGUI.UITabControlBaseMenuTabs.UnSelectTab(false);
                else
                    _rootGUI.UITabControlBaseMenuTabs.SelectTab(_shownTabIndex, isCall: false, judge: false);
                return;
            }

            _shownTabIndex = index;
            _rootGUI.Main.gameObject.SetActive(false);
        }

        private void OnTabReclick(UITab tab)
        {
            ReturnToLobby();
        }

        private void ReturnToLobby()
        {
            _shownTabIndex = -1;
            HideSelectedSubModule();
            _rootGUI.Main.gameObject.SetActive(true);
            _rootGUI.UITabControlBaseMenuTabs.UnSelectTab(false);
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
            UIManager.Instance.Open(UIModuleName.POPUP_CHEST_INFO_MODULE);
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
            UIManager.Instance.Open(UIModuleName.LOBBY_MENU_MODULE);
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
