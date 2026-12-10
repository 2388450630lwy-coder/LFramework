using System;
using System.Threading;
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
        UniTask<bool> PrepareAsync(Transform parent, CancellationToken cancellationToken);
        void OpenView(Action<IUIModule> applyArgs);
        void RefreshView(Action<IUIModule> applyArgs);
        void SuspendView();
        void ResumeView(object state);
        void CloseView(bool playExitAnim);
        void SetInputEnabled(bool isEnabled);
        object CaptureState();
        void RestoreState(object state);
        void Hide();
        void HideImmediately();
        void Dispose();
    }
}
