namespace Game.Core
{
    /// <summary>
    /// L0/L1 系统层整型事件 ID（1xxx 系统，2xxx 引擎）
    /// </summary>
    public enum GameEventId
    {
        ApplicationFocusChanged = 1001,
        ConfigLoadComplete = 1002,
        LanguageChanged = 1003,
    }

    public sealed class GameEventArgs
    {
        public int IntParam;
        public float FloatParam;
        public string StringParam;
        public object UserData;

        public void Clear()
        {
            IntParam = 0;
            FloatParam = 0f;
            StringParam = null;
            UserData = null;
        }
    }
}
