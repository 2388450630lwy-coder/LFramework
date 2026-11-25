// AUTO-GENERATED
// 2026-06-18 02:13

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
        }
    }
}
