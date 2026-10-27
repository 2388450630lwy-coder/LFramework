using System;

namespace Game.Editor.Common
{
    public sealed class EditorCommand : IEditorCommand
    {
        private readonly Action _execute;
        private readonly Func<bool> _canExecute;

        public string Name { get; }

        public bool CanExecute
        {
            get { return _canExecute?.Invoke() ?? true; }
        }

        public EditorCommand(string name, Action execute, Func<bool> canExecute = null)
        {
            Name = name ?? string.Empty;
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public void Execute()
        {
            if (CanExecute)
                _execute.Invoke();
        }
    }
}
