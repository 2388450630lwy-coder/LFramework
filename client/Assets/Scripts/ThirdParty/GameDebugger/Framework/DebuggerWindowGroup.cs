using System.Collections.Generic;
using Game.Logger;

namespace Debugger
{
    public class DebuggerWindowGroup : IDebuggerGroupWindow
    {
        private readonly List<KeyValuePair<string, IDebuggerWindow>> _debuggerWindows;
        private int _selectedIndex;
        private List<string> _debuggerWindowNames;

        public DebuggerWindowGroup()
        {
            _debuggerWindows = new List<KeyValuePair<string, IDebuggerWindow>>();
            _selectedIndex = 0;
            _debuggerWindowNames = new List<string>();
        }

        public int DebuggerWindowCount => _debuggerWindows.Count;

        public int SelectedIndex 
        { 
            get => _selectedIndex; 
            set => _selectedIndex = value; 
        }

        public IDebuggerWindow SelectedWindow
        {
            get
            {
                if (_selectedIndex >= _debuggerWindows.Count)
                    return null;
                
                return _debuggerWindows[_selectedIndex].Value;
            }
        }

        public IDebuggerWindow GetDebuggerWindow(string path)
        {
            if (string.IsNullOrEmpty(path))
                return null;

            int pos = path.IndexOf('/');
            if (pos < 0 || pos >= path.Length - 1)
                return InternalGetDebuggerWindow(path);

            string debuggerWindowGroupName = path.Substring(0, pos);
            string leftPath = path.Substring(pos + 1);

            DebuggerWindowGroup debuggerWindowGroup = (DebuggerWindowGroup)InternalGetDebuggerWindow(debuggerWindowGroupName);
            if (debuggerWindowGroup == null)
                return null;

            return debuggerWindowGroup.GetDebuggerWindow(leftPath);
        }

        private IDebuggerWindow InternalGetDebuggerWindow(string name)
        {
            foreach (KeyValuePair<string, IDebuggerWindow> debuggerWindow in _debuggerWindows)
            {
                if (debuggerWindow.Key == name)
                {
                    return debuggerWindow.Value;
                }
            }

            return null;
        }

        public string[] GetDebuggerWindowNames()
        {
            return _debuggerWindowNames.ToArray();
        }

        public bool SelectDebuggerWindow(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }

            int pos = path.IndexOf('/');
            if (pos < 0 || pos >= path.Length - 1)
            {
                return InternalSelectDebuggerWindow(path);
            }

            string debuggerWindowGroupName = path.Substring(0, pos);
            string leftPath = path.Substring(pos + 1);
            DebuggerWindowGroup debuggerWindowGroup = (DebuggerWindowGroup)InternalGetDebuggerWindow(debuggerWindowGroupName);
            if (debuggerWindowGroup == null || !InternalSelectDebuggerWindow(debuggerWindowGroupName))
            {
                return false;
            }

            return debuggerWindowGroup.SelectDebuggerWindow(leftPath);
        }

        private bool InternalSelectDebuggerWindow(string name)
        {
            for (int i = 0; i < _debuggerWindows.Count; i++)
            {
                if (_debuggerWindows[i].Key == name)
                {
                    _selectedIndex = i;
                    return true;
                }
            }

            return false;
        }


        public void RegisterDebuggerWindow(string path, IDebuggerWindow debuggerWindow)
        {
            if (string.IsNullOrEmpty(path))
            {
                GameLogger.LogError("Path is invalid.");
                return;
            }

            int pos = path.IndexOf('/');
            if (pos < 0 || pos >= path.Length - 1)
            {
                if (InternalGetDebuggerWindow(path) != null)
                {
                    GameLogger.LogError("Debugger window has been registered.");
                    return;
                }

                _debuggerWindows.Add(new KeyValuePair<string, IDebuggerWindow>(path, debuggerWindow));
                _debuggerWindowNames.Add(path);
                debuggerWindow.Init();
            }
            else
            {
                string debuggerWindowGroupName = path.Substring(0, pos);
                string leftPath = path.Substring(pos + 1);
                DebuggerWindowGroup debuggerWindowGroup = (DebuggerWindowGroup)InternalGetDebuggerWindow(debuggerWindowGroupName);
                if (debuggerWindowGroup == null)
                {
                    if (InternalGetDebuggerWindow(debuggerWindowGroupName) != null)
                    {
                        GameLogger.LogError("Debugger window has been registered, can not create debugger window group.");
                        return;
                    }

                    debuggerWindowGroup = new DebuggerWindowGroup();
                    _debuggerWindows.Add(new KeyValuePair<string, IDebuggerWindow>(debuggerWindowGroupName, debuggerWindowGroup));
                    _debuggerWindowNames.Add(debuggerWindowGroupName);
                }

                debuggerWindowGroup.RegisterDebuggerWindow(leftPath, debuggerWindow);
            }
        }

        public bool UnregisterDebuggerWindow(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                GameLogger.LogError("UnregisterDebuggerWindow path is invalid.");
                return false;
            }

            int pos = path.IndexOf('/');
            if (pos < 0 || pos >= path.Length - 1)
            {
                IDebuggerWindow debuggerWindow = InternalGetDebuggerWindow(path);
                bool result = _debuggerWindows.Remove(new KeyValuePair<string, IDebuggerWindow>(path, debuggerWindow));
                debuggerWindow.Dispose();
                _debuggerWindowNames.Remove(path);
                return result;
            }

            string debuggerWindowGroupName = path.Substring(0, pos);
            string leftPath = path.Substring(pos + 1);
            DebuggerWindowGroup debuggerWindowGroup = (DebuggerWindowGroup)InternalGetDebuggerWindow(debuggerWindowGroupName);
            if (debuggerWindowGroup == null)
            {
                return false;
            }

            return debuggerWindowGroup.UnregisterDebuggerWindow(leftPath);
        }

        public void Init()
        {

        }

        public void Enter()
        {
            SelectedWindow?.Enter();
        }

        public void Draw()
        {
            SelectedWindow?.Draw();
        }

        public void Update(float elapseSeconds, float realElapseSeconds)
        {
            SelectedWindow?.Update(elapseSeconds, realElapseSeconds);
        }

        public void Leave()
        {
            SelectedWindow?.Leave();
        }

        public void Dispose()
        {
            foreach (KeyValuePair<string, IDebuggerWindow> debuggerWindow in _debuggerWindows)
            {
                debuggerWindow.Value?.Dispose();
            }

            _debuggerWindows.Clear();
        }
    }
}