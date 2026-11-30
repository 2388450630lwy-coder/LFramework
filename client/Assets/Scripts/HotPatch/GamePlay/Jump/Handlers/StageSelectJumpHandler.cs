using cfg;
using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Core.UI.Module;

namespace Game.GamePlay.Jump.Handlers
{
    public sealed class StageSelectJumpHandler : IJumpHandler
    {
        public JumpType JumpType => JumpType.StageSelect;

        public JumpCheckResult Check(in JumpParam param)
        {
            if (UIManager.Instance == null || !UIManager.Instance.IsReady)
                return JumpCheckResult.Fail();

            return JumpCheckResult.Ok;
        }

        public UniTask<bool> ExecuteAsync(JumpParam param)
        {
            IUIModule module = param.HasArgs
                ? UIManager.Instance.Open(UIModuleName.PLAY_STAGE_SELECT_MODULE, param)
                : UIManager.Instance.Open(UIModuleName.PLAY_STAGE_SELECT_MODULE);

            return UniTask.FromResult(module != null);
        }
    }
}
