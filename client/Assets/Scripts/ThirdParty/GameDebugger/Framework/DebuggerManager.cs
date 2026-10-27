using Game.Logger;

namespace Debugger
{
    public partial class DebuggerManager : IDebuggerManager
    {
        private readonly IDebuggerGroupWindow _debuggerWindowRoot;
        private bool _isActive = false;

        public DebuggerManager()
        {
            _debuggerWindowRoot = new DebuggerWindowGroup();
            _isActive = false;
            RegisterDebuggerWindows();
        }

        public bool ActiveWindow
        {
            get => _isActive;
            set => _isActive = value;
        }

        public IDebuggerGroupWindow DebuggerWindowRoot => _debuggerWindowRoot;

        public void RegisterDebuggerWindow(string path, IDebuggerWindow debuggerWindow)
        {
            if (string.IsNullOrEmpty(path))
            {
                GameLogger.LogError("RegisterDebuggerWindow path is invalid.");
                return;
            }

            if (debuggerWindow == null)
            {
                GameLogger.LogError("RegisterDebuggerWindow debuggerWindow is null.");
                return;
            }

            _debuggerWindowRoot.RegisterDebuggerWindow(path, debuggerWindow);
        }

        public void UnregisterDebuggerWindow(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                GameLogger.LogError("UnregisterDebuggerWindow path is invalid.");
                return;
            }

            _debuggerWindowRoot.UnregisterDebuggerWindow(path);
        }


        public bool SelectDebuggerWindow(string path)
        {
            return _debuggerWindowRoot.SelectDebuggerWindow(path);
        }

        public bool TryGetDebuggerWindow(string path, out IDebuggerWindow window)
        {
            window = null;
            if (_debuggerWindowRoot != null && _debuggerWindowRoot.GetDebuggerWindow(path) != null)
            {
                window = _debuggerWindowRoot.GetDebuggerWindow(path);
                return true;
            }

            return false;
        }
    }
}
