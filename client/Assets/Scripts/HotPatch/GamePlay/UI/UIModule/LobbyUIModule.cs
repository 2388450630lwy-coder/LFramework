using Game.Core;
using Game.Core.UI.Atlas;
using Game.Core.UI.Module;
using Game.GamePlay.Model;

namespace Game.GamePlay.UI
{
    public class LobbyUIModule : BaseUIModule<LobbyGUI>
    {
        public LobbyUIModule(string moduleName) : base(moduleName)
        {
        }

        protected override void OnInit()
        {
        }

        protected override void OnShow()
        {
            AddEventListeners();
            RefreshUI();
        }

        private void AddEventListeners()
        {
            rootGUI.BtnMenu.SetClick(OnClickMenu);
            RegisterEvent<PlayerDataChangedEvent>(OnPlayerDataChanged);
            RegisterEvent<ItemDataChangedEvent>(OnItemDataChanged);
        }

        private void RemoveEventListeners()
        {
            rootGUI.BtnMenu.RemoveClick(OnClickMenu);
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
            
            string avatarIcon = SpritePathHelper.GetAvatarSpritePath(PlayerModel.Instance.AvatarId);
            string frameIcon = SpritePathHelper.GetAvatarFrameSpritePath(PlayerModel.Instance.AvatarFrameId);
            rootGUI.ImgPlayerAvatar.SetSprite(avatarIcon);
            rootGUI.ImgPlayerAvatarFrame.SetSprite(frameIcon);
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
            RemoveEventListeners();
        }

        protected override void OnDispose()
        {

        }

        private void OnClickMenu()
        {
            UIManager.Instance.OpenAbove(UIModuleName.LOBBY_MENU_MODULE);
        }
    }
}
