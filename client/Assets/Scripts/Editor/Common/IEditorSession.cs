namespace Game.Editor.Common
{
    public interface IEditorSession
    {
        string Status { get; }

        string Context { get; }

        bool IsDirty { get; }

        int ErrorCount { get; }
    }
}
