namespace Debugger
{
    public interface IDebuggerGroupWindow : IDebuggerWindow
    {
        int DebuggerWindowCount { get; }
        
        int SelectedIndex { get; set; }

        IDebuggerWindow SelectedWindow { get; }

        string[] GetDebuggerWindowNames();

        IDebuggerWindow GetDebuggerWindow(string path);

        bool SelectDebuggerWindow(string path);
        void RegisterDebuggerWindow(string path, IDebuggerWindow debuggerWindow);
        bool UnregisterDebuggerWindow(string path);
    }
}