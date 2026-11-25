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
                RegisterModels();
                RegisterServices();
                RegisterCtrls();
                IsReady = true;
            }
            catch (Exception error)
            {
                GameLogger.LogError($"ControllerManager initialization failed. Error={error}");
            }
        }

        protected override void OnUpdate()
        {
            if (IsReady)
                _controllers.Update(Time.deltaTime);
        }

        protected override void OnRelease()
        {
            IsReady = false;
            _controllers.Dispose();
            _services.Dispose();
            _models.Dispose();
        }

        public T GetModel<T>() where T : class, IGameModel
        {
            return _models.Get<T>();
        }

        public T GetService<T>() where T : class, IGameService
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
            _models.Register<LoginModel>(model => ((IGameModel)model).Init());
            _models.Register<PlayerModel>(model => ((IGameModel)model).Init());
            _models.Register<ItemModel>(model => ((IGameModel)model).Init());
            _models.Register<AnnouncementModel>(model => ((IGameModel)model).Init());
        }

        private void RegisterServices()
        {
            _services.Register<LoginService>(service => ((IGameService)service).Init());
            _services.Register<PlayerService>(service => ((IGameService)service).Init());
            _services.Register<AnnouncementService>(service => ((IGameService)service).Init());
        }

        private void RegisterCtrls()
        {
            RegisterCtrl<RedDotCtrl>(GameCtrlName.RedDotCtrl);
        }
    }
}
