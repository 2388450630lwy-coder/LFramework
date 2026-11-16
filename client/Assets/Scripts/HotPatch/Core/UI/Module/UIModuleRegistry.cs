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
            Register<AnnouncementUIModule>(UIModuleName.ANNOUNCEMENT_MODULE, hideMainHud: false, UILayerType.Popup);
            Register<LoadingUIModule>(UIModuleName.LOADING_MODULE, hideMainHud: false, UILayerType.Loading);
            Register<CommonToastMessageUIModule>(UIModuleName.COMMON_TOAST_MESSAGE_MODULE,
                hideMainHud: false, UILayerType.Loading);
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
