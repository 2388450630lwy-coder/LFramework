using System;
using Game.GamePlay.UI;
namespace Game.Core.UI.Module
{
    public static class UIModuleRegistry
    {
        public static void RegisterAll()
        {
            Register<LoginUIModule>(UIModuleName.LOGIN_MODULE, hideMainHud: false, UILayerType.Middle);
            Register<LobbyUIModule>(UIModuleName.LOBBY_MODULE, hideMainHud: false, UILayerType.Middle);
            Register<LobbyMenuUIModule>(UIModuleName.LOBBY_MENU_MODULE, hideMainHud: false, UILayerType.Popup);
            Register<PlayerProfileUIModule>(UIModuleName.PLAYER_PROFILE_MODULE, hideMainHud: false, UILayerType.Popup);
            Register<PlayerProfileSettingsUIModule>(UIModuleName.PLAYER_PROFILE_SETTINGS_MODULE, hideMainHud: false, UILayerType.Popup);
            Register<ChangeNameUIModule>(UIModuleName.CHANGE_NAME_MODULE, hideMainHud: false, UILayerType.Popup);
            Register<SettingUIModule>(UIModuleName.SETTING_MODULE, hideMainHud: false, UILayerType.Popup);
            Register<LanguageUIModule>(UIModuleName.LANGUAGE_MODULE, hideMainHud: false, UILayerType.Popup);
            Register<AcheivementUIModule>(UIModuleName.ACHIEVEMENT_MODULE, hideMainHud: false, UILayerType.Middle);
            Register<DailyBonus7DayUIModule>(UIModuleName.DAILY_LOGIN_MODULE, hideMainHud: false, UILayerType.Popup);
            Register<MailboxListUIModule>(UIModuleName.INBOX_MODULE, hideMainHud: false, UILayerType.Popup);
            Register<SaveModeUIModule>(UIModuleName.SAVE_MODE_MODULE, hideMainHud: false, UILayerType.Middle);
            Register<AnnouncementUIModule>(UIModuleName.ANNOUNCEMENT_MODULE, hideMainHud: false, UILayerType.Popup);
            Register<ReconnectUIModule>(UIModuleName.RECONNECT_MODULE, hideMainHud: false, UILayerType.Loading);
            Register<LoadingUIModule>(UIModuleName.LOADING_MODULE, hideMainHud: false, UILayerType.Loading);
            Register<CommonToastMessageUIModule>(UIModuleName.COMMON_TOAST_MESSAGE_MODULE, hideMainHud: false, UILayerType.Loading);
            Register<RankingUIModule>(UIModuleName.RANKING_MODULE, hideMainHud: false, UILayerType.Popup);
            Register<MissionUIModule>(UIModuleName.MISSION_MODULE, hideMainHud: false, UILayerType.Popup);
            Register<ClanUIModule>(UIModuleName.CLAN_MODULE, hideMainHud: false, UILayerType.Popup);
            Register<ChatUIModule>(UIModuleName.CHAT_MODULE, hideMainHud: false, UILayerType.Popup);
            Register<PlayStageSelectUIModule>(UIModuleName.PLAY_STAGE_SELECT_MODULE, hideMainHud: false, UILayerType.Middle);
            Register<PopupChestInfoUIModule>(UIModuleName.POPUP_CHEST_INFO_MODULE, hideMainHud: false, UILayerType.Popup);
            Register<PassUIModule>(UIModuleName.PASS_MODULE, hideMainHud: false, UILayerType.Middle);
        }

        public static void Register<TModule>(string moduleKey, bool hideMainHud = false, UILayerType layer = UILayerType.Middle)
            where TModule : IUIModule
        {
            UIModuleManager.RegisterModule(moduleKey, typeof(TModule), hideMainHud, layer);
        }

        public static void Register(string moduleKey, Type moduleType, bool hideMainHud = false, UILayerType layer = UILayerType.Middle)
        {
            UIModuleManager.RegisterModule(moduleKey, moduleType, hideMainHud, layer);
        }
    }
}
