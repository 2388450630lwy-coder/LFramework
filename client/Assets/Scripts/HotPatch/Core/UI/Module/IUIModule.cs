using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Game.Core.UI.Module
{
    public interface IUIModule
    {
        bool IsLoaded { get; }
        bool IsShown { get; }
        bool IsDestroyed { get; }
        bool IsPlayingExitAnim { get; }
        float AutoDestroyTime { get; }
        Transform ViewTransform { get; }
        bool HasBackMask { get; }
        Action BackMaskClick { get; }

        void SetParent(Transform parent);
        bool TryEnter();
        UniTask<bool> LoadAsync(Transform parent);
        void Show(Action<IUIModule> applyArgs);
        void ReShow(Action<IUIModule> applyArgs);
        void Suspend();
        void Resume(object state);
        void HideView(bool shouldPlayExitAnim);
        void SetInputEnabled(bool isEnabled);
        object CaptureNavigationState();
        void RestoreNavigationState(object state);
        void Hide();
        void HideImmediately();
        void Dispose();
    }
}
