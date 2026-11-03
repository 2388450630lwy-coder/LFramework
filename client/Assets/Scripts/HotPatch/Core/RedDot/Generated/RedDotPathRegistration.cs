// AUTO-GENERATED
// 2026-06-18 02:13

namespace Game.Core
{
    public static class RedDotPathsRegistration
    {
        public static void RegisterAll()
        {
            if (RedDotManager.Instance == null)
                return;

            RegisterAll(RedDotManager.Instance);
        }

        public static void RegisterAll(RedDotManager mgr)
        {
            if (mgr == null)
                return;

            mgr.RegisterNode(RedDotPaths.Root, 0L, true);
        }
    }
}
