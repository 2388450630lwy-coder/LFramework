using System;
using cfg;
using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Logger;
using LogChannel = Game.Logger.Channel;
using UnityEngine;

namespace Game.GamePlay.Jump.Handlers
{
    public sealed class OpenUrlJumpHandler : IJumpHandler
    {
        public JumpType JumpType => JumpType.OpenUrl;

        public JumpCheckResult Check(in JumpParam param)
        {
            string url = param.GetString(0);
            if (!TryValidateUrl(url))
            {
                GameLogger.LogWarning($"OpenUrlJumpHandler.Check failed, invalid url. JumpId={param.JumpId}, Url={url}", LogChannel.UI);
                return JumpCheckResult.Fail();
            }

            return JumpCheckResult.Ok;
        }

        public UniTask<bool> ExecuteAsync(JumpParam param)
        {
            string url = param.GetString(0);
            if (!TryValidateUrl(url))
                return UniTask.FromResult(false);

            Application.OpenURL(url);
            return UniTask.FromResult(true);
        }

        private static bool TryValidateUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return false;

            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri uri))
                return false;

            return uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;
        }
    }
}
