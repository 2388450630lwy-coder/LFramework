using System;
using Game.GamePlay.UI;
namespace Game.Core.UI.Module
{
    public static class UIModuleRegistry
    {
        public static void RegisterAll()
        {
            Register<LoginUIModule>(UIModuleName.LOGIN_MODULE, UILayerType.Middle);
            Register<LobbyUIModule>(UIModuleName.LOBBY_MODULE, UILayerType.Middle);
            Register<ShopUIModule>(UIModuleName.SHOP_MODULE, UILayerType.Base);
            Register<EquipmentUIModule>(UIModuleName.EQUIPMENT_MODULE, UILayerType.Base);
            Register<CollectionListUIModule>(UIModuleName.COLLECTION_MODULE, UILayerType.Base);
            Register<BagUIModule>(UIModuleName.BAG_MODULE, UILayerType.Base);
            Register<LobbyMenuUIModule>(UIModuleName.LOBBY_MENU_MODULE, UILayerType.Popup);
            Register<PlayerProfileUIModule>(UIModuleName.PLAYER_PROFILE_MODULE, UILayerType.Popup);
            Register<PlayerProfileSettingsUIModule>(UIModuleName.PLAYER_PROFILE_SETTINGS_MODULE, UILayerType.Popup);
            Register<ChangeNameUIModule>(UIModuleName.CHANGE_NAME_MODULE, UILayerType.Popup);
            Register<SettingUIModule>(UIModuleName.SETTING_MODULE, UILayerType.Popup);
            Register<LanguageUIModule>(UIModuleName.LANGUAGE_MODULE, UILayerType.Popup);
            Register<AcheivementUIModule>(UIModuleName.ACHIEVEMENT_MODULE, UILayerType.Middle);
            Register<DailyBonus7DayUIModule>(UIModuleName.DAILY_LOGIN_MODULE, UILayerType.Popup);
            Register<MailboxListUIModule>(UIModuleName.INBOX_MODULE, UILayerType.Popup);
            Register<SaveModeUIModule>(UIModuleName.SAVE_MODE_MODULE, UILayerType.Middle);
            Register<AnnouncementUIModule>(UIModuleName.ANNOUNCEMENT_MODULE, UILayerType.Popup);
            Register<ReconnectUIModule>(UIModuleName.RECONNECT_MODULE, UILayerType.Loading);
            Register<LoadingUIModule>(UIModuleName.LOADING_MODULE, UILayerType.Loading);
            Register<CommonToastMessageUIModule>(UIModuleName.COMMON_TOAST_MESSAGE_MODULE, UILayerType.Loading);
            Register<RankingUIModule>(UIModuleName.RANKING_MODULE, UILayerType.Popup);
            Register<MissionUIModule>(UIModuleName.MISSION_MODULE, UILayerType.Popup);
            Register<ClanUIModule>(UIModuleName.CLAN_MODULE, UILayerType.Popup);
            Register<ChatUIModule>(UIModuleName.CHAT_MODULE, UILayerType.Popup);
            Register<PlayStageSelectUIModule>(UIModuleName.PLAY_STAGE_SELECT_MODULE, UILayerType.Middle);
            Register<PopupChestInfoUIModule>(UIModuleName.POPUP_CHEST_INFO_MODULE, UILayerType.Popup);
            Register<PassUIModule>(UIModuleName.PASS_MODULE, UILayerType.Middle);
        }

        public static void Register<TModule>(string moduleKey, UILayerType layer = UILayerType.Middle)
            where TModule : IUIModule
        {
            UIModuleManager.RegisterModule(moduleKey, typeof(TModule), layer);
        }

        public static void Register(string moduleKey, Type moduleType, UILayerType layer = UILayerType.Middle)
        {
            UIModuleManager.RegisterModule(moduleKey, moduleType, layer);
        }
    }
}
