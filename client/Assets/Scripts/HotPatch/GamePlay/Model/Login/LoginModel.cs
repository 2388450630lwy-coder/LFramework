using Cysharp.Threading.Tasks;
using Game.Core;
using Game.GamePlay.Service;

namespace Game.GamePlay.Model
{
    public class LoginModel : GameModel<LoginModel>
    {
        private string _sessionToken;

        public LoginState State { get; private set; }
        public string Account { get; private set; }
        public uint ErrorCode { get; private set; }

        internal string SessionToken
        {
            get { return _sessionToken; }
        }

        protected override void OnInit()
        {
            Reset();
        }

        public override void Dispose()
        {
            Reset();
        }

        public async UniTask<bool> LoginAsync(string account, string password)
        {
            return await LoginService.Instance.LoginAsync(account, password);
        }

        internal void Reset()
        {
            SetState(LoginState.Idle, string.Empty, 0, null);
        }

        internal void BeginLogin(string account)
        {
            SetState(LoginState.LoggingIn, account, 0, null);
            PublishStateChanged();
        }

        internal void ApplyResponse(string account, uint errorCode, string token)
        {
            bool isSuccess = errorCode == 0;
            SetState(isSuccess ? LoginState.Succeeded : LoginState.Failed, account, errorCode, isSuccess ? token : null);
            PublishStateChanged();
        }

        internal void ApplyNetworkFailure(string account)
        {
            SetState(LoginState.Failed, account, 0, null);
            PublishStateChanged();
        }

        internal void CancelLogin()
        {
            Reset();
            PublishStateChanged();
        }

        private void PublishStateChanged()
        {
            EventManager.Instance.BroadcastEvent(new LoginStateChangedEvent(State));
        }

        private void SetState(LoginState state, string account, uint errorCode, string token)
        {
            _sessionToken = token;
            State = state;
            Account = account ?? string.Empty;
            ErrorCode = errorCode;
        }
    }
}
