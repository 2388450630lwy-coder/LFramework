using System.Collections.Generic;

namespace Game.Core.UI.Navigation
{
    internal sealed class UIStackChange
    {
        public List<UIEntry> NextStack { get; }
        public List<UIEntry> VisiblePages { get; }
        public List<UIEntry> PagesToShow { get; }
        public List<UIEntry> PagesToSuspend { get; }
        public List<UIEntry> PagesToClose { get; }

        // 已挂起的页面关闭时不重复发送隐藏事件。
        public List<UIEntry> PagesToHide { get; }

        public UIEntry Target => NextStack.Count > 0 ? NextStack[^1] : null;
        public bool IsTargetAlreadyVisible => Target != null && !PagesToShow.Contains(Target);

        public UIStackChange(List<UIEntry> next, List<UIEntry> visible, List<UIEntry> previousVisible, List<UIEntry> closed)
        {
            NextStack = next;
            VisiblePages = visible;
            PagesToClose = closed;
            PagesToShow = visible.FindAll(entry => !previousVisible.Contains(entry));
            PagesToHide = previousVisible.FindAll(entry => !visible.Contains(entry));
            PagesToSuspend = PagesToHide.FindAll(next.Contains);
        }
    }
}
