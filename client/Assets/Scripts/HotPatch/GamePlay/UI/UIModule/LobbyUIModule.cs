using Game.Core;
using Game.Core.UI.Module;
using Game.GamePlay.Model;

namespace Game.GamePlay.UI
{
    public class LobbyUIModule : BaseUIModule<LobbyGUI>
    {
        private PlayerAvatarSubUIModule _playerAvatar;

        public LobbyUIModule(string moduleName) : base(moduleName)
        {
        }

        protected override void OnInit()
        {
            _playerAvatar = AddSubModule<PlayerAvatarSubUIModule>(rootGUI.TransPlayerAvatar);
        }

        protected override void OnShow()
        {
            RefreshUI();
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
            RegisterEvent<PlayerDataChangedEvent>(OnPlayerDataChanged);
            RegisterEvent<ItemDataChangedEvent>(OnItemDataChanged);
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
            UnregisterEvent<PlayerDataChangedEvent>(OnPlayerDataChanged);
            UnregisterEvent<ItemDataChangedEvent>(OnItemDataChanged);
        }

        private void OnPlayerDataChanged(PlayerDataChangedEvent change)
        {
            RefreshPlayerInfo();
        }

        private void OnItemDataChanged(ItemDataChangedEvent change)
        {
            RefreshCurrency();
        }

        private void RefreshUI()
        {
            if (rootGUI == null)
                return;

            RefreshPlayerInfo();
            RefreshCurrency();
        }

        private void RefreshPlayerInfo()
        {
            rootGUI.TxtPlayerName.SetText(PlayerModel.Instance.Nickname);
            rootGUI.TxtPlayerLevel.SetText("{0}", PlayerModel.Instance.Level);

            _playerAvatar.Show(new PlayerAvatarShowData(PlayerAvatarShowData.OpenTarget.PlayerProfile, 
                PlayerModel.Instance.AvatarId, PlayerModel.Instance.AvatarFrameId));
        }

        private void RefreshCurrency()
        {
            var coinCount = ItemModel.Instance.GetItemCount(GlobalData.CoinItemId);
            var diamondCount = ItemModel.Instance.GetItemCount(GlobalData.DiamondItemId);
            rootGUI.TxtCoinCount.SetText("{0}", coinCount);
            rootGUI.TxtDiamondCount.SetText("{0}", diamondCount);
        }



        protected override void OnHide()
        {
        }

        protected override void OnDispose()
        {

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
