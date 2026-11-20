using System.Collections.Generic;

namespace Game.Core.UI.Module
{
    public static partial class UIModuleManager
    {
        internal static IEnumerable<IUIModule> GetModules()
        {
            foreach (IUIModule module in _moduleDict.Values)
                yield return module;

            foreach (IUIModule module in _sceneUIModuleDict.Values)
                yield return module;

            foreach (IUIModule module in _freeUIModuleDict.Values)
                yield return module;
        }

        internal static void NotifyPresentationChanged()
        {
            PresentationChanged?.Invoke();
        }

        public static bool TryGet(string name, out IUIModule module)
        {
            return _sceneUIModuleDict.TryGetValue(name, out module) || _moduleDict.TryGetValue(name, out module);
        }

        public static bool IsInActivatedModuleList(IUIModule module)
        {
            return module != null
                && !string.IsNullOrEmpty(module.Name)
                && _activatedModuleNames.Contains(module.Name);
        }

        public static bool IsInActivatedModuleList(string moduleName)
        {
            return !string.IsNullOrEmpty(moduleName) && _activatedModuleNames.Contains(moduleName);
        }

        public static bool IsUIAllClose()
        {
            return _activatedModuleList.Count == 0;
        }

        public static bool IsUIAllCloseWithout(HashSet<string> withoutName)
        {
            foreach (IUIModule module in _activatedModuleList)
            {
                if (module != null && !withoutName.Contains(module.Name))
                    return false;
            }

            return true;
        }
    }
}
