using System;
using Cysharp.Threading.Tasks;
using Game.Core.UI.View;
using Game.Logger;
using UnityEngine;
using Channel = Game.Logger.Channel;

namespace Game.Core.UI.Module
{
    /// <summary>
    /// 页面和子模块共用的视图基类，负责绑定 GUI、管理可见期间的监听并释放视图。
    /// </summary>
    public abstract partial class UIViewModule<T> where T : BaseGUI, new()
    {
        protected T _rootGUI;

        protected GameObject LoadedInstance { get; private set; }
        protected bool IsInitialized { get; set; }
        public bool IsListening { get; private set; }
        public bool IsDestroyed { get; protected set; }
        public abstract bool IsShown { get; }

        public abstract void Hide();

        public virtual void Dispose()
        {
            IsDestroyed = true;
            try
            {
                SetListening(false);
                UnregisterAllEvents();
                if (IsInitialized)
                    OnDispose();

                DisposeSubModules();
            }
            finally
            {
                IsInitialized = false;
                ResetViewState();
                _rootGUI = null;

                GameObject instance = LoadedInstance;
                LoadedInstance = null;
                if (instance != null)
                    instance.SetActive(false);

                UIAssetLoader.ReleaseInstance(instance);
            }
        }

        /// <summary>绑定 GUI 后初始化一次。从池中复用实例时跳过此回调。</summary>
        protected virtual void OnInit() { }

        /// <summary>页面打开时设置初始状态。子模块随父页面重新可见时也会调用。</summary>
        protected virtual void OnShow() { }

        /// <summary>页面关闭时清理本次打开的状态。子模块随父页面隐藏时也会调用。</summary>
        protected virtual void OnHide() { }

        /// <summary>已初始化的实例最终销毁时释放资源，进入回收池时不会调用。</summary>
        protected virtual void OnDispose() { }

        // 可见时订阅，挂起或关闭时取消。只被遮罩挡住输入的页面仍继续监听。
        protected virtual void AddShowEventListener() { }
        protected virtual void RemoveShowEventListener() { }

        protected abstract void ResetViewState();

        public void RegisterEvent<TEvent>(Action<TEvent> handler)
        {
            EventManager.Instance?.RegisterEvent(this, handler);
        }

        public void UnregisterEvent<TEvent>(Action<TEvent> handler)
        {
            EventManager.Instance?.UnregisterEvent(handler);
        }

        public void UnregisterAllEvents()
        {
            EventManager.Instance?.UnregisterEvent(this);
        }

        public void BroadcastEvent<TEvent>(TEvent eventData)
        {
            EventManager.Instance?.BroadcastEvent(eventData);
        }

        protected virtual UniTask<GameObject> InstantiateViewAsync(string address, Transform parent)
        {
            return UIAssetLoader.InstantiatePrefabAsync(address, parent);
        }

        protected void BindGui(Transform guiTransform)
        {
            _rootGUI ??= new T();
            _rootGUI.Bind(guiTransform);
        }

        protected bool TryBindLoadedView(GameObject instance, string address, Transform subRoot = null)
        {
            // 异步加载完成时，原页面或页签可能已被关闭。
            if (IsDestroyed)
            {
                UIAssetLoader.ReleaseInstance(instance);
                return false;
            }

            if (instance == null)
                return false;

            LoadedInstance = instance;
            instance.SetActive(false);
            Transform view = instance.transform;
            view.name = address.Substring(address.LastIndexOf('/') + 1);
            view.localScale = Vector3.one;
            if (subRoot != null)
            {
                view.SetParent(subRoot, false);
                if (view is RectTransform rect)
                    rect.StretchFullScreen();
            }

            BindGui(view);
            if (_rootGUI.Main != null)
                _rootGUI.Main.GetOrAddComponent<MatchScreen>().ConvertScreen(StretchMode.FullScreen);

            return true;
        }

        protected void SetListening(bool isListening)
        {
            if (IsListening == isListening)
                return;

            IsListening = isListening;
            if (isListening)
                AddShowEventListener();
            else
                RemoveShowEventListener();
        }
    }
}
