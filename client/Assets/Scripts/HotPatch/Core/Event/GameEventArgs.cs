namespace Game.Core
{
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
