using Game.GamePlay.UI;

namespace Game.Core.UI.Module
{
    internal static class UIModuleRegistry
    {
        internal static void RegisterAll(UIManager manager)
        {
            // Base
            manager.RegisterModule<LobbyUIModule>(UIModuleName.LOBBY_MODULE, UILayerType.Base,
                defaultMode: UINavigationMode.Reset, coverMode: UICoverMode.None, canBack: false);

            // Middle
            manager.RegisterModule<LoginUIModule>(UIModuleName.LOGIN_MODULE, UILayerType.Middle, canBack: false);
            manager.RegisterModule<AcheivementUIModule>(UIModuleName.ACHIEVEMENT_MODULE, UILayerType.Middle,
                coverMode: UICoverMode.HidePrevious);
            manager.RegisterModule<SaveModeUIModule>(UIModuleName.SAVE_MODE_MODULE, UILayerType.Middle,
                coverMode: UICoverMode.HidePrevious);
            manager.RegisterModule<RankingUIModule>(UIModuleName.RANKING_MODULE, UILayerType.Middle,
                coverMode: UICoverMode.HidePrevious);
            manager.RegisterModule<MissionUIModule>(UIModuleName.MISSION_MODULE, UILayerType.Middle,
                coverMode: UICoverMode.HidePrevious);
            manager.RegisterModule<ClanUIModule>(UIModuleName.CLAN_MODULE, UILayerType.Middle,
                coverMode: UICoverMode.HidePrevious);
            manager.RegisterModule<ChatUIModule>(UIModuleName.CHAT_MODULE, UILayerType.Middle,
                coverMode: UICoverMode.HidePrevious);
            manager.RegisterModule<PlayStageSelectUIModule>(UIModuleName.PLAY_STAGE_SELECT_MODULE, UILayerType.Middle,
                coverMode: UICoverMode.HidePrevious);
            manager.RegisterModule<PassUIModule>(UIModuleName.PASS_MODULE, UILayerType.Middle,
                coverMode: UICoverMode.HidePrevious);

            // Popup
            manager.RegisterModule<LobbyMenuUIModule>(UIModuleName.LOBBY_MENU_MODULE, UILayerType.Popup);
            manager.RegisterModule<PlayerProfileUIModule>(UIModuleName.PLAYER_PROFILE_MODULE, UILayerType.Popup);
            manager.RegisterModule<PlayerProfileSettingsUIModule>(UIModuleName.PLAYER_PROFILE_SETTINGS_MODULE,
                UILayerType.Popup);
            manager.RegisterModule<ChangeNameUIModule>(UIModuleName.CHANGE_NAME_MODULE, UILayerType.Popup);
            manager.RegisterModule<SettingUIModule>(UIModuleName.SETTING_MODULE, UILayerType.Popup);
            manager.RegisterModule<LanguageUIModule>(UIModuleName.LANGUAGE_MODULE, UILayerType.Popup);
            manager.RegisterModule<DailyBonus7DayUIModule>(UIModuleName.DAILY_LOGIN_MODULE, UILayerType.Popup);
            manager.RegisterModule<MailboxListUIModule>(UIModuleName.INBOX_MODULE, UILayerType.Popup);
            manager.RegisterModule<AnnouncementUIModule>(UIModuleName.ANNOUNCEMENT_MODULE, UILayerType.Popup);
            manager.RegisterModule<PopupChestInfoUIModule>(UIModuleName.POPUP_CHEST_INFO_MODULE, UILayerType.Popup);
            manager.RegisterModule<ItemDetailUIModule>(UIModuleName.ITEM_DETAIL_MODULE, UILayerType.Popup,
                instanceMode: UIInstanceMode.Multiple);

            // Overlay
            manager.RegisterModule<ReconnectUIModule>(UIModuleName.RECONNECT_MODULE, UILayerType.Loading,
                defaultMode: UINavigationMode.Overlay, canBack: false);
            manager.RegisterModule<LoadingUIModule>(UIModuleName.LOADING_MODULE, UILayerType.Loading,
                defaultMode: UINavigationMode.Overlay, canBack: false);
            manager.RegisterModule<CommonToastMessageUIModule>(UIModuleName.COMMON_TOAST_MESSAGE_MODULE, UILayerType.Top,
                defaultMode: UINavigationMode.Overlay, coverMode: UICoverMode.None, canBack: false,
                acceptsInput: false);
        }
    }
}
