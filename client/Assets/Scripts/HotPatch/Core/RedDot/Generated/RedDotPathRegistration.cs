// AUTO-GENERATED
// 2026-11-26 19:40

using Game.Core;

namespace Game.Core
{
    public static class RedDotPathsRegistration
    {
        public static void RegisterAll(RedDotCtrl ctrl)
        {
            if (ctrl == null)
                return;

            ctrl.RegisterNode(RedDotPaths.Root, 0L, true);
            ctrl.RegisterNode(RedDotPaths.Root_Announcement, RedDotPaths.Root, true);
        }
    }
}
