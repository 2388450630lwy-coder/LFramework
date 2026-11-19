using UnityEngine;

namespace Game.Core.UI.Module
{
    public interface ISubUIModule
    {
        void Setup(ISubEventHandler eventHandler, Transform root, bool isParentShow, bool isSelfShow = true);
        void Setup(ISubEventHandler eventHandler, string subName, Transform parent, bool isParentShow, bool isAutoLoad = true);
        void OnParentActive(bool active);
        void Show();
        void Show<TData>(TData data);
        void Hide();
        void Dispose();
    }
}