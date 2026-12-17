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
        void Show();
        void Show(IUIData data);
        void Hide();
        void Dispose();

        void OnParentVisibilityChanged(bool isParentShown);
    }
}
