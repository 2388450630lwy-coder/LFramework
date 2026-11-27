namespace Game.GamePlay.Model
{
    public enum LoginState
    {
        Idle,
        LoggingIn,
        Succeeded,
        Failed,
        Reconnecting,
        LoggingOut,
        SessionExpired
    }
}
