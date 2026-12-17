using Cysharp.Threading.Tasks;
using Game.Core.UI.Module;

namespace Game.Core.UI.Navigation
{
    internal enum UIRequestType
    {
        Open,
        Back,
        PopTo,
        Close,
        CloseAll,
    }

    /// <summary>排队期间栈可能变化，执行时再查找目标。</summary>
    internal sealed class UIRequest
    {
        public UIRequestType Type { get; }
        public UIEntry Candidate { get; set; }
        public UINavigationMode Mode { get; set; }
        public string GUIName { get; set; }
        public long? EntryId { get; set; }
        public IUIData Data { get; set; }
        public bool ShouldPlayExitAnim { get; set; }
        public bool IsCanceled { get; set; }
        public UniTaskCompletionSource<UIStackChange> Completion { get; } = new();

        public UIRequest(UIRequestType type)
        {
            Type = type;
        }
    }
}
