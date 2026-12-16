using System;
using System.Collections.Generic;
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
        bool BlocksInputBelow { get; }
        bool IsInputBlocked { get; }
        bool IsListening { get; }
        IReadOnlyList<ISubUIModule> SubModules { get; }
        Action BackMaskClick { get; }

        void SetParent(Transform parent);
        bool TryEnter();
        UniTask<bool> LoadAsync(Transform parent);
        void Show(Action<IUIModule> applyArgs);
        void ReShow(Action<IUIModule> applyArgs);
        void SetInputBlocked(bool isBlocked);
        bool TryHandleBack();
        void Suspend();
        void Resume();
        void HideView(bool shouldPlayExitAnim);
        void Hide();
        void Dispose();
    }
}
