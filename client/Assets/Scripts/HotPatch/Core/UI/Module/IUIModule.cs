using UnityEngine;

namespace Game.Core.UI.Module
{
    public interface IUIModule : IModule
    {
        string Name { get; }
        bool IsLoaded { get; }
        bool IsShow { get; }
        bool CanShow { get; }
        bool HideMainHud { get; }
        float AutoDestroyTime { get; }
        void InitData(object data = null);
        void InitSceneUI();
        void SetParent(Transform p, bool hideMainHud = false);
        void Show();
        void Hide();
        void HideImmediately();
        void SetAutoDestroyTime(float time);
        bool IsDestroy { get; }
    }
}
