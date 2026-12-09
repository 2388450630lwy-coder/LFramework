using cfg;
using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Core.UI.Module;

namespace Game.GamePlay.Jump.Handlers
{
    public sealed class LobbyJumpHandler : IJumpHandler
    {
        public JumpType JumpType => JumpType.Lobby;

        public JumpCheckResult Check(in JumpParam param)
        {
            if (UIManager.Instance == null || !UIManager.Instance.IsReady)
                return JumpCheckResult.Fail();

            return JumpCheckResult.Ok;
        }

        public UniTask<bool> ExecuteAsync(JumpParam param)
        {
            IUIModule module = param.HasArgs
                ? UIManager.Instance.Open(UIModuleName.LOBBY_MODULE, param, OpenOption.ClearStack)
                : UIManager.Instance.Open(UIModuleName.LOBBY_MODULE, OpenOption.ClearStack);

            return UniTask.FromResult(module != null);
        }
    }
}
