using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Game.Core.UI.Module
{
    public interface IUIModule : IDisposable
    {
        IUIData UIData { get; set; }

        bool IsLoaded { get; }
        bool IsShown { get; }
        bool IsDestroyed { get; }

        Transform ViewTransform { get; }
        bool HasBackMask { get; }

        bool IsPlayingExitAnim { get; }
        float AutoDestroyTime { get; }

        bool TryEnter(IUIData data);
        UniTask<bool> LoadAsync(Transform parent);
        void SetParent(Transform parent);

        void Show(IUIData data);
        void Refresh(IUIData data);
        void Suspend();
        void Resume(IUIData data = null);
        void Close(bool shouldPlayExitAnim);
        void Hide();
    }
}
