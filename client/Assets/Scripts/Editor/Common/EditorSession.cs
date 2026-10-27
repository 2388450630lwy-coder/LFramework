using System;

namespace Game.Editor.Common
{
    public sealed class EditorSession : IEditorSession
    {
        private readonly Func<bool> _isDirty;

        public string Status { get; private set; } = "就绪";

        public string Context { get; private set; }

        public bool IsDirty
        {
            get { return _isDirty?.Invoke() ?? false; }
        }

        public int ErrorCount { get; private set; }

        public EditorSession(Func<bool> isDirty = null)
        {
            _isDirty = isDirty;
        }

        public void SetPresentation(string status, string context = null, int errorCount = 0)
        {
            Status = string.IsNullOrWhiteSpace(status) ? "就绪" : status;
            Context = context;
            ErrorCount = Math.Max(0, errorCount);
        }
    }
}
