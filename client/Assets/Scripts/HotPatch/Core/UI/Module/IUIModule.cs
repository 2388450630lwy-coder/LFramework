using UnityEngine;

namespace Game.Core.UI.Module
{
    public interface IUIModule : IModule
    {
        string Name { get; }
        Transform Root { get; }
        bool IsModal { get; }
        bool IsLoaded { get; }
        bool IsShow { get; }
        bool CanShow { get; }
        bool HideMainHud { get; }
        float AutoDestroyTime { get; }
        void InitSceneUI();
        void SetParent(Transform p, bool hideMainHud = false);
        void Show();
        void Show<TData>(TData data);
        void Hide();
        void HideImmediately();
        void SetAutoDestroyTime(float time);
        bool IsDestroy { get; }
    }
}
