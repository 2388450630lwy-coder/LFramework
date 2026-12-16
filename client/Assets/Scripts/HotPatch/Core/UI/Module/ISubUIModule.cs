using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Game.Core.UI.Module
{
    public interface ISubUIModule
    {
        bool IsShown { get; }
        bool IsLoading { get; }
        void Setup(Transform root, bool isParentShown, bool isSelfShown = true);
        UniTask<bool> LoadAsync(string prefabAddress, Transform parent, bool isParentShown);
        void OnParentVisibilityChanged(bool isParentShown);
        void Show();
        void Show<TData>(TData data);
        void Hide();
        void Dispose();
    }
}
