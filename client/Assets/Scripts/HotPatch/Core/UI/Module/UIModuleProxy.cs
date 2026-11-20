using System;
using Game.Logger;
using Game.Core.UI.Events;
using UnityEngine;

namespace Game.Core.UI.Module
{
    public class UIModuleProxy : IUIModule
    {
        private IUIModule _module;
        private bool _hideMainHud;

        public string Name => _module.Name;

        public Transform Root => _module.Root;

        public bool IsModal => _module.IsModal;

        public bool IsLoaded => _module.IsLoaded;

        public bool IsShow => _module.IsShow;

        public bool CanShow => _module.CanShow;

        public float AutoDestroyTime => _module.AutoDestroyTime;

        public IUIModule Module => _module;

        public bool HideMainHud => _hideMainHud;

        private string _debugName;
        private string _debugLog;

        public UIModuleProxy(IUIModule module)
        {
            _module = module;
            _debugName = _module?.Name;
        }

        public bool IsDestroy
        {
            get
            {
                if (_module == null)
                    return true;

                return _module.IsDestroy;
            }
        }

        public void Init()
        {
        }

        public void SetParent(Transform p, bool hideMainHud = false)
        {
            _hideMainHud = hideMainHud;
            _module.SetParent(p, hideMainHud);
        }

        public void DoLoad()
        {
            _module.DoLoad();
        }

        public void Show()
        {
            _module.Show();
        }

        public void Show<TData>(TData data)
        {
            _module.Show(data);
        }

        public void Start()
        {
        }

        public void Stop()
        {
        }

        public void Hide()
        {
            _module.Hide();
        }

        public void HideImmediately()
        {
            _module.HideImmediately();
        }

        public void SetAutoDestroyTime(float time)
        {
            _module.SetAutoDestroyTime(time);
        }

        public void Dispose()
        {
            _module.Dispose();

#if UNITY_EDITOR
            var frames = new global::System.Diagnostics.StackTrace(true).GetFrames();
            _debugLog = string.Empty;
            foreach (var frame in frames)
            {
                _debugLog += $"Func: {frame.GetMethod()}   {frame.GetFileName()}    {frame.GetFileLineNumber()} \n";
            }
#endif
        }

        public bool HasEventListener<TEvent>()
        {
            return _module.HasEventListener<TEvent>();
        }

        public void RegisterEvent<TEvent>(Action<TEvent> handler)
        {
            _module.RegisterEvent(handler);
        }

        public void UnregisterEvent<TEvent>(Action<TEvent> handler)
        {
            if (_module == null)
            {
                GameLogger.LogError($"UIModuleProxy.UnregisterEvent failed, inner module is null. ModuleKey={_debugName}", Channel.UI);
                if (!string.IsNullOrEmpty(_debugLog))
                    GameLogger.LogError(_debugLog, Channel.UI);
                return;
            }

            _module.UnregisterEvent(handler);
        }

        public void UnregisterAllEvents()
        {
            _module.UnregisterAllEvents();
        }

        public void BroadcastEvent<TEvent>(TEvent eventData)
        {
            _module.BroadcastEvent(eventData);
        }

        public void InitSceneUI()
        {
            _module?.InitSceneUI();
        }
    }
}
