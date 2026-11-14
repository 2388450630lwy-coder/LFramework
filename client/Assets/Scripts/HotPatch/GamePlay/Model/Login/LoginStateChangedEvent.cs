namespace Game.GamePlay.Model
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