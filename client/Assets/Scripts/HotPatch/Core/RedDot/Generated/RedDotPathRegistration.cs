// AUTO-GENERATED
// 2026-11-25 22:36

using Game.Core;

namespace Game.Core
{
    public static class RedDotPathsRegistration
    {
        public static void RegisterAll()
        {
            if (RedDotCtrl.Instance == null)
                return;

            RegisterAll(RedDotCtrl.Instance);
        }
        public static void RegisterAll(RedDotCtrl ctrl)
        {
            if (ctrl == null)
                return;

            ctrl.RegisterNode(RedDotPaths.Root, 0L, true);
            ctrl.RegisterNode(RedDotPaths.Root_Announcement, RedDotPaths.Root, true);
        }
    }
}
