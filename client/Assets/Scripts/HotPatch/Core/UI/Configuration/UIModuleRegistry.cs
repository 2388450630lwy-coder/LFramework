using System.Collections.Generic;
using Game.Core.UI.Navigation;
using Game.GamePlay.UI;
using Game.Logger;

namespace Game.Core.UI.Module
{
    internal sealed class UIModuleRegistry
    {
        private readonly Dictionary<string, UIModuleRegistration> _registrations = new();

        private void Register<TModule>(string guiName, UILayerType layer, UIInstanceMode instanceMode = UIInstanceMode.Singleton, 
            UINavigationMode navigationMode = UINavigationMode.Push, UICoverMode coverMode = UICoverMode.None) where TModule : IUIModule
        {
            var registration = new UIModuleRegistration(guiName, typeof(TModule), layer, instanceMode, navigationMode, coverMode);
            if (!_registrations.TryAdd(guiName, registration))
                GameLogger.LogWarning($"UI module already registered. GUIName={guiName}", Channel.UI);
        }

        public UIModuleRegistration Get(string guiName)
        {
            if (!string.IsNullOrEmpty(guiName) && _registrations.TryGetValue(guiName, out var registration))
                return registration;

            GameLogger.LogWarning($"UI module is not registered. GUIName={guiName}", Channel.UI);
            return null;
        }

        public void Clear()
        {
            _registrations.Clear();
        }

        public void RegisterAll()
        {
            // Base
            Register<LobbyUIModule>(UIModuleName.LOBBY_MODULE, UILayerType.Base, navigationMode: UINavigationMode.Reset);

            // Middle
            Register<LoginUIModule>(UIModuleName.LOGIN_MODULE, UILayerType.Middle);
            Register<AcheivementUIModule>(UIModuleName.ACHIEVEMENT_MODULE, UILayerType.Middle, coverMode: UICoverMode.HidePrevious);
            Register<SaveModeUIModule>(UIModuleName.SAVE_MODE_MODULE, UILayerType.Middle, coverMode: UICoverMode.HidePrevious);
            Register<RankingUIModule>(UIModuleName.RANKING_MODULE, UILayerType.Middle, coverMode: UICoverMode.HidePrevious);
            Register<MissionUIModule>(UIModuleName.MISSION_MODULE, UILayerType.Middle, coverMode: UICoverMode.HidePrevious);
            Register<ClanUIModule>(UIModuleName.CLAN_MODULE, UILayerType.Middle, coverMode: UICoverMode.HidePrevious);
            Register<ChatUIModule>(UIModuleName.CHAT_MODULE, UILayerType.Middle, coverMode: UICoverMode.HidePrevious);
            Register<PlayStageSelectUIModule>(UIModuleName.PLAY_STAGE_SELECT_MODULE, UILayerType.Middle, coverMode: UICoverMode.HidePrevious);
            Register<PassUIModule>(UIModuleName.PASS_MODULE, UILayerType.Middle, coverMode: UICoverMode.HidePrevious);

            // Popup
            Register<LobbyMenuUIModule>(UIModuleName.LOBBY_MENU_MODULE, UILayerType.Popup);
            Register<PlayerProfileUIModule>(UIModuleName.PLAYER_PROFILE_MODULE, UILayerType.Popup);
            Register<PlayerProfileSettingsUIModule>(UIModuleName.PLAYER_PROFILE_SETTINGS_MODULE, UILayerType.Popup);
            Register<ChangeNameUIModule>(UIModuleName.CHANGE_NAME_MODULE, UILayerType.Popup);
            Register<SettingUIModule>(UIModuleName.SETTING_MODULE, UILayerType.Popup);
            Register<LanguageUIModule>(UIModuleName.LANGUAGE_MODULE, UILayerType.Popup);
            Register<DailyBonus7DayUIModule>(UIModuleName.DAILY_LOGIN_MODULE, UILayerType.Popup);
            Register<MailboxListUIModule>(UIModuleName.INBOX_MODULE, UILayerType.Popup);
            Register<AnnouncementUIModule>(UIModuleName.ANNOUNCEMENT_MODULE, UILayerType.Popup);
            Register<PopupChestInfoUIModule>(UIModuleName.POPUP_CHEST_INFO_MODULE, UILayerType.Popup);
            Register<ItemDetailUIModule>(UIModuleName.ITEM_DETAIL_MODULE, UILayerType.Popup, instanceMode: UIInstanceMode.Multiple);

            // Free
            Register<ReconnectUIModule>(UIModuleName.RECONNECT_MODULE, UILayerType.Loading, navigationMode: UINavigationMode.Free);
            Register<LoadingUIModule>(UIModuleName.LOADING_MODULE, UILayerType.Loading, navigationMode: UINavigationMode.Free);
            Register<CommonToastMessageUIModule>(UIModuleName.COMMON_TOAST_MESSAGE_MODULE, UILayerType.Top, navigationMode: UINavigationMode.Free);
        }
    }
}
