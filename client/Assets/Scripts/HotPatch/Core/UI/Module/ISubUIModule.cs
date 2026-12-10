using UnityEngine;

namespace Game.Core.UI.Module
{
    public interface ISubUIModule
    {
        void Setup(Transform root, bool isParentShown, bool isSelfShown = true);
        void Setup(string prefabAddress, Transform parent, bool isParentShown, bool isAutoLoad = true);
        void OnParentVisibilityChanged(bool isParentShown);
        void Show();
        void Show<TData>(TData data);
        void Hide();
        void Dispose();
    }
}
