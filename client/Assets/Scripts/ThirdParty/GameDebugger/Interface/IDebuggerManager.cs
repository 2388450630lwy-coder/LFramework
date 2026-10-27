namespace Debugger
{
    public interface IDebuggerManager
    {
        bool ActiveWindow
        {
            get;
            set;
        }

        IDebuggerGroupWindow DebuggerWindowRoot
        {
            get;
        }

        void RegisterDebuggerWindow(string path, IDebuggerWindow debuggerWindow);
        void UnregisterDebuggerWindow(string path);
        bool SelectDebuggerWindow(string path);
        bool TryGetDebuggerWindow(string path, out IDebuggerWindow window);
        void Dispose();
    }
}