using System;
using System.Collections.Generic;
using cfg;
using Cysharp.Threading.Tasks;
using Game.GamePlay.Jump;
using Game.Logger;
using LogChannel = Game.Logger.Channel;

namespace Game.Core
{
    public sealed class JumpCtrl : GameController<JumpCtrl>
    {
        private readonly Dictionary<JumpType, IJumpHandler> _handlers = new();
        private Func<JumpParam, JumpCheckResult> _globalGuard;
        private bool _isJumping;

        public bool IsJumping => _isJumping;

        protected override void OnInit()
        {
            _handlers.Clear();
            _globalGuard = null;
            _isJumping = false;
            JumpRegistry.RegisterAll(this);
        }

        protected override void OnDispose()
        {
            _handlers.Clear();
            _globalGuard = null;
            _isJumping = false;
        }

        public void Register(IJumpHandler handler)
        {
            if (handler == null)
            {
                GameLogger.LogWarning("JumpCtrl.Register ignored, handler is null.", LogChannel.UI);
                return;
            }

            if (!_handlers.TryAdd(handler.JumpType, handler))
                GameLogger.LogWarning($"JumpCtrl.Register duplicate handler ignored. JumpType={handler.JumpType}", LogChannel.UI);
        }

        public void SetGlobalGuard(Func<JumpParam, JumpCheckResult> globalGuard)
        {
            _globalGuard = globalGuard;
        }

        public bool CanJump(int jumpId, out string failTipKey, object runtimeArg = null)
        {
            return TryResolve(jumpId, runtimeArg, out _, out _, out failTipKey);
        }

        public async UniTask<bool> TryJumpAsync(int jumpId, object runtimeArg = null, bool showFailTip = true)
        {
            if (_isJumping)
            {
                GameLogger.LogWarning($"JumpCtrl.TryJumpAsync ignored, another jump is in progress. JumpId={jumpId}", LogChannel.UI);
                return false;
            }

            if (!TryResolve(jumpId, runtimeArg, out IJumpHandler handler, out JumpParam param, out string failTipKey))
            {
                if (showFailTip && !string.IsNullOrEmpty(failTipKey))
                    ToastHelper.WarningKey(failTipKey);

                return false;
            }

            _isJumping = true;
            try
            {
                return await handler.ExecuteAsync(param);
            }
            finally
            {
                _isJumping = false;
            }
        }

        private bool TryResolve(int jumpId, object runtimeArg, out IJumpHandler handler, out JumpParam param,
            out string failTipKey)
        {
            handler = null;
            param = default;
            failTipKey = null;

            ConfigDataManager configManager = ConfigDataManager.Instance;
            if (configManager == null || !configManager.IsLoaded || configManager.TbJump == null)
            {
                GameLogger.LogError($"JumpCtrl.TryResolve failed, TbJump is not loaded. JumpId={jumpId}", LogChannel.UI);
                return false;
            }

            Jump config = configManager.TbJump.GetOrDefault(jumpId);
            if (config == null)
            {
                GameLogger.LogWarning($"JumpCtrl.TryResolve failed, jump config not found. JumpId={jumpId}", LogChannel.UI);
                return false;
            }

            if (!_handlers.TryGetValue(config.JumpType, out handler))
            {
                GameLogger.LogWarning($"JumpCtrl.TryResolve failed, handler not registered. JumpId={jumpId}, JumpType={config.JumpType}", LogChannel.UI);
                return false;
            }

            param = new JumpParam(config.Id, config.IntParams, config.StrParams, runtimeArg);
            if (_globalGuard != null)
            {
                JumpCheckResult guardResult = _globalGuard(param);
                if (!guardResult.IsSuccess)
                {
                    failTipKey = guardResult.FailTipKey;
                    return false;
                }
            }

            JumpCheckResult checkResult = handler.Check(in param);
            if (!checkResult.IsSuccess)
            {
                failTipKey = checkResult.FailTipKey;
                return false;
            }

            return true;
        }
    }
}
