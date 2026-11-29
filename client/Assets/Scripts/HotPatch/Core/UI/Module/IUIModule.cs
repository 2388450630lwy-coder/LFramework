using Game.Core.UI.Events;
using UnityEngine;

namespace Game.Core.UI.Module
{
    public interface IUIModule : IModuleEventSource
    {
        string Name { get; }
        bool IsLoaded { get; }
        bool IsShow { get; }
        bool CanShow { get; }
        float AutoDestroyTime { get; }
        bool IsDestroy { get; }
        void DoLoad();
        void Init();
        void Dispose();
        void SetParent(Transform parent);
        void Show();
        void Show<TData>(TData data);
        void RestoreShow();
        void Hide();
        void HideImmediately();
        void SetAutoDestroyTime(float time);
    }
}
