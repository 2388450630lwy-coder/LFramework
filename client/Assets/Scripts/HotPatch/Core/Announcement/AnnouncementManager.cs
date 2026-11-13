using System;
using Cysharp.Threading.Tasks;
using Game.Core.UI.Module;
using Game.GamePlay.Model;
using Game.Logger;

namespace Game.Core
{
    public sealed class AnnouncementManager : GameSingleObject<AnnouncementManager>
    {
        protected override void OnInit()
        {
        }

        protected override void OnUpdate()
        {
        }

        protected override void OnRelease()
        {
        }

        public void Load(Action onComplete)
        {
            LoadForLaunchAsync(onComplete).Forget();
        }

        public void TryOpenLaunchAnnouncementAboveIfReady()
        {
            if (!AnnouncementModel.Instance.TryPrepareUiFromCache() || !AnnouncementModel.Instance.HasDisplayableData)
                return;

            UIManager.Instance?.OpenAbove(UIModuleName.ANNOUNCEMENT_MODULE);
        }

        private async UniTask LoadForLaunchAsync(Action onComplete)
        {
            try
            {
                await AnnouncementModel.Instance.PrepareForLaunchAsync();
            }
            catch (OperationCanceledException)
            {
                // 框架释放会取消启动准备，仍需完成队列回调。
            }
            catch (Exception error)
            {
                GameLogger.LogError($"AnnouncementManager.LoadForLaunchAsync failed. Error={error}", Game.Logger.Channel.Resource);
            }
            finally
            {
                onComplete?.Invoke();
            }
        }
    }
}
