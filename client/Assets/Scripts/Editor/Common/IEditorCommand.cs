namespace Game.Editor.Common
{
    public interface IEditorCommand
    {
        string Name { get; }

        bool CanExecute { get; }

        void Execute();
    }
}
