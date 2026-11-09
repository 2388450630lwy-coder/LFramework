using Game.GamePlay.Model;

namespace Game.GamePlay.Service
{
    public readonly struct LoginStateChangedEvent
    {
        public LoginState State { get; }

        public LoginStateChangedEvent(LoginState state)
        {
            State = state;
        }
    }
}
