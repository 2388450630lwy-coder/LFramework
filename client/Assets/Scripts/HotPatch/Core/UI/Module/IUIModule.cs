using UnityEngine;

namespace Game.Core.UI.Module
{
    public interface IUIModule
    {
        string Name { get; }
        bool IsLoaded { get; }
        bool IsShow { get; }
        bool IsDestroy { get; }
        bool IsPlayingExitAnim { get; }
        float AutoDestroyTime { get; }

        void SetParent(Transform parent);
        bool TryEnter();
        void Show();
        void Show<TData>(TData data);
        void RestoreShow();
        void Hide();
        void HideImmediately();
        void Dispose();
    }
}
