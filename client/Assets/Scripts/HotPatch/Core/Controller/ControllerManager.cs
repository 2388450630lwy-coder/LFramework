using System;
using Game.Core.Internal;
using Game.GamePlay.Model;
using Game.GamePlay.Service;
using Game.Logger;
using UnityEngine;

namespace Game.Core
{
    public class ControllerManager : GameSingleObject<ControllerManager>
    {
        private readonly ManagedObjectRegistry _models = new();
        private readonly ManagedObjectRegistry _services = new();
        private readonly ControllerRegistry _controllers = new();

        public bool IsReady { get; private set; }

        protected override void OnInit()
        {
            try
            {
                RegisterCtrls();
                RegisterModels();
                RegisterServices();
                IsReady = true;
            }
            catch (Exception error)
            {
                GameLogger.LogError($"ControllerManager initialization failed. Error={error}");
            }
        }

        protected override void OnUpdate()
        {
            if (!IsReady)
                return;
            
            _controllers.Update(Time.deltaTime);
        }

        protected override void OnLateUpdate()
        {
            if (!IsReady)
                return;

            _controllers.Get<RedDotCtrl>()?.FlushNotifications();
        }

        protected override void OnRelease()
        {
            IsReady = false;
            _services.Dispose();
            _models.Dispose();
            _controllers.Dispose();
        }

        public T GetModel<T>() where T : class, IManagedObject
        {
            return _models.Get<T>();
        }

        public T GetService<T>() where T : class, IManagedObject
        {
            return _services.Get<T>();
        }

        public bool RegisterCtrl<T>(GameCtrlName name) where T : GameController, new()
        {
            return _controllers.Register<T>(name);
        }

        public T GetCtrl<T>() where T : GameController
        {
            return _controllers.Get<T>();
        }

        public bool TryGetCtrl<T>(GameCtrlName name, out T controller) where T : GameController
        {
            return _controllers.TryGet(name, out controller);
        }

        public bool TryEnter<T>(GameCtrlName name, out T controller) where T : GameController
        {
            controller = null;
            return IsReady && _controllers.TryEnter(name, out controller);
        }

        public bool Exit(GameCtrlName name)
        {
            return IsReady && _controllers.Exit(name);
        }

        public void ExitAll()
        {
            if (IsReady)
                _controllers.ExitAll();
        }

        private void RegisterModels()
        {
            _models.Register<LoginModel>();
            _models.Register<PlayerModel>();
            _models.Register<ItemModel>();
            _models.Register<RedDotModel>();
            _models.Register<AnnouncementModel>();
        }

        private void RegisterServices()
        {
            _services.Register<LoginService>();
            _services.Register<PlayerService>();
            _services.Register<AnnouncementService>();
        }

        private void RegisterCtrls()
        {
            RegisterCtrl<RedDotCtrl>(GameCtrlName.RedDotCtrl);
            RegisterCtrl<JumpCtrl>(GameCtrlName.JumpCtrl);
        }
    }
}
