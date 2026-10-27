using System;
using Game.Core;
using Game.Logger;

namespace Game.Core.UI.Module
{
    public sealed class UIModulePoolItem
    {
        public string ModuleName { get; private set; }

        public static UIModulePoolItem Get(string moduleName, Action<UIModulePoolItem> onReached, float delaySeconds)
        {
            var item = new UIModulePoolItem { ModuleName = moduleName };
            if (TimerManager.TryGetInstance(out TimerManager timerManager))
            {
                timerManager.AddDelay(delaySeconds, () => onReached?.Invoke(item), item);
            }
            else
            {
                GameLogger.LogWarning($"UIModulePoolItem timer unavailable, destroy immediately. Module={moduleName}", Channel.UI);
                onReached?.Invoke(item);
            }

            return item;
        }

        public static void Release(UIModulePoolItem item)
        {
            if (item == null)
                return;

            if (TimerManager.TryGetInstance(out TimerManager timerManager))
                timerManager.RemoveByOwner(item);
        }
    }
}
