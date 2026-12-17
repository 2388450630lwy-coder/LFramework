using cfg;
using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Core.UI.Module;
using Game.GamePlay.UI;

namespace Game.GamePlay.Jump.Handlers
{
    public sealed class LobbyJumpHandler : IJumpHandler
    {
        public JumpType JumpType => JumpType.Lobby;

        public JumpCheckResult Check(in JumpParam param)
        {
            if (UIManager.Instance?.IsReady != true)
                return JumpCheckResult.Fail();

            return JumpCheckResult.Ok;
        }

        public async UniTask<bool> ExecuteAsync(JumpParam param)
        {
            var module = await UIManager.Instance.OpenAsync(UIModuleName.LOBBY_MODULE);
            if (module is not LobbyUIModule lobby)
                return false;

            lobby.ReturnToLobby();
            return true;
        }
    }
}
