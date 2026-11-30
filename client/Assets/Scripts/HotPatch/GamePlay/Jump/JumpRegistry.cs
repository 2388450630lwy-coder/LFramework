using Game.Core;
using Game.GamePlay.Jump.Handlers;

namespace Game.GamePlay.Jump
{
    public static class JumpRegistry
    {
        public static void RegisterAll(JumpCtrl ctrl)
        {
            if (ctrl == null)
                return;

            ctrl.Register(new LobbyJumpHandler());
            ctrl.Register(new MissionJumpHandler());
            ctrl.Register(new SettingJumpHandler());
            ctrl.Register(new AnnouncementJumpHandler());
            ctrl.Register(new StageSelectJumpHandler());
            ctrl.Register(new OpenUrlJumpHandler());
        }
    }
}
