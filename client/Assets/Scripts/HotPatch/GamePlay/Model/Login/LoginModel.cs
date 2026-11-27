using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Core.Network;
using Game.GamePlay.Service;

namespace Game.GamePlay.Model
{
    public class LoginModel : GameModel<LoginModel>
    {
        private const string LastAccountPrefsKey = "LoginLastAccount";

        private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);
        private readonly CancellationTokenSource _lifetime = new();
        private bool _inLobby;
        private string _sessionToken;

        public LoginState State { get; private set; }
        public string Account { get; private set; }

        public string LastAccount => LocalDataPrefs.Global.GetString(LastAccountPrefsKey);

        internal string SessionToken
        {
            get { return _sessionToken; }
        }

        protected override void OnInit()
        {
            Reset();
            EventManager.Instance.RegisterEvent<NetworkStateChangedEvent>(this, OnNetworkStateChanged);
        }

        public override void Dispose()
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
            EventManager.Instance?.UnregisterEvent(this);
            Reset();
        }

        public async UniTask<bool> LoginAsync(string account)
        {
            var scenes = ScenesManager.Instance;
            if (State is not (LoginState.Idle or LoginState.Failed) || scenes.IsBusy)
                return false;

            CancellationToken token = _lifetime.Token;
            SetState(LoginState.LoggingIn, account, null);
            PublishStateChanged();
            if (await LoginService.Instance.AuthenticateAsync(account) != AuthenticationResult.Succeeded)
            {
                if (!token.IsCancellationRequested)
                {
                    SetState(LoginState.Failed, account, null);
                    PublishStateChanged();
                }
                return false;
            }

            if (!await scenes.LoadSingleAsync(SceneLocations.Lobby))
            {
                if (!token.IsCancellationRequested)
                {
                    ClearLoginData(LoginState.Idle);
                    NetWorkManager.Instance.Disconnect();
                }
                return false;
            }

            if (token.IsCancellationRequested)
                return false;

            _inLobby = true;
            LocalDataPrefs.Global.SetString(LastAccountPrefsKey, account);
            if (!NetWorkManager.Instance.IsConnected)
                StartReconnecting();

            return true;
        }

        public async UniTask<bool> RegisterAsync(string account)
        {
            return await LoginService.Instance.RegisterAsync(account);
        }

        internal void ClearLoginData(LoginState nextState)
        {
            _inLobby = false;
            SetState(nextState, string.Empty, null);
            LocalDataPrefs.Global.DeleteKey(LastAccountPrefsKey);
            ClearPlayerData();
            PublishStateChanged();
        }

        private void Reset()
        {
            SetState(LoginState.Idle, string.Empty, null);
        }

        internal void ApplyAuthenticated(string account, string token)
        {
            SetState(LoginState.Succeeded, account, token);
            PublishStateChanged();
        }

        private void OnNetworkStateChanged(NetworkStateChangedEvent change)
        {
            if (_inLobby && State == LoginState.Succeeded && change.PreviousState == NetworkConnectionState.Connected
                && change.Reason is NetworkStateChangeReason.ConnectionLost or NetworkStateChangeReason.ApplicationPaused)
                StartReconnecting();
        }

        private void StartReconnecting()
        {
            long playerId = PlayerModel.Instance.PlayerId;
            SetState(LoginState.Reconnecting, Account, null);
            ClearPlayerData();
            PublishStateChanged();
            RestoreSessionAsync(Account, playerId, _lifetime.Token).Forget();
        }

        private async UniTask RestoreSessionAsync(string account, long playerId, CancellationToken token)
        {
            // 等断线回调结束后再发起新连接。
            await UniTask.Yield(PlayerLoopTiming.Update, token);
            while (State == LoginState.Reconnecting)
            {
                await UniTask.WaitUntil(() => !NetWorkManager.Instance.IsPaused, cancellationToken: token);
                AuthenticationResult result = await LoginService.Instance.AuthenticateAsync(account, playerId);
                if (result == AuthenticationResult.Succeeded || token.IsCancellationRequested)
                    return;
                if (result == AuthenticationResult.Rejected)
                {
                    SetState(LoginState.SessionExpired, account, null);
                    NetWorkManager.Instance.Disconnect();
                    PublishStateChanged();
                    return;
                }

                await UniTask.Delay(RetryDelay, ignoreTimeScale: true, cancellationToken: token);
            }
        }

        private void ClearPlayerData()
        {
            LocalDataPrefs.SetPlayerId(0);
            PlayerModel.Instance.Reset();
            ItemModel.Instance.Reset();
        }

        private void PublishStateChanged()
        {
            EventManager.Instance.BroadcastEvent(new LoginStateChangedEvent(State));
        }

        private void SetState(LoginState state, string account, string token)
        {
            _sessionToken = token;
            State = state;
            Account = account ?? string.Empty;
        }
    }
}
