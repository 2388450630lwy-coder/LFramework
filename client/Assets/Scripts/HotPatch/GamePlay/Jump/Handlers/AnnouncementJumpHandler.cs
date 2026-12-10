using cfg;
using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Core.UI.Module;

namespace Game.GamePlay.Jump.Handlers
{
    public sealed class AnnouncementJumpHandler : IJumpHandler
    {
        public JumpType JumpType => JumpType.Announcement;

        public JumpCheckResult Check(in JumpParam param)
        {
            if (UIManager.Instance?.IsReady != true)
                return JumpCheckResult.Fail();

            return JumpCheckResult.Ok;
        }

        public async UniTask<bool> ExecuteAsync(JumpParam param)
        {
            return await UIManager.Instance.NavigateAsync(UIModuleName.ANNOUNCEMENT_MODULE) != null;
        }
    }
}
