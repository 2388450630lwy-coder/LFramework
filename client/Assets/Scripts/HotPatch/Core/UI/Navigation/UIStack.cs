using System.Collections.Generic;

namespace Game.Core.UI.Navigation
{
    /// <summary>显示成功后才提交新栈。</summary>
    internal sealed class UIStack
    {
        private List<UIEntry> _entries = new();
        private List<UIEntry> _visible = new();

        public IReadOnlyList<UIEntry> Entries => _entries;
        private UIEntry Top => _entries.Count > 0 ? _entries[^1] : null;

        public UIStackChange Open(UIEntry candidate, UINavigationMode mode)
        {
            var registration = candidate.Registration;
            UIEntry existing = registration.IsSingleton ? _entries.FindLast(entry => entry.Registration == registration) : null;

            switch (mode)
            {
                case UINavigationMode.Push:
                    return existing != null ? PopTo(existing.Id) : Push(candidate);
                case UINavigationMode.Replace:
                    return existing != null ? PopTo(existing.Id) : Replace(candidate);
                case UINavigationMode.Switch when registration.Layer == UILayerType.Middle:
                case UINavigationMode.Reset:
                    return Reset(existing ?? candidate);
                default:
                    return null;
            }
        }

        public UIStackChange Back()
        {
            if (_entries.Count < 2)
                return null;

            if (Top.ReturnEntryId is long id && id != Top.Id)
                return PopTo(id) ?? PopToIndex(_entries.Count - 2);

            return PopToIndex(_entries.Count - 2);
        }

        public UIStackChange PopTo(long id)
        {
            return PopToIndex(_entries.FindLastIndex(entry => entry.Id == id));
        }

        public UIStackChange PopTo(string guiName)
        {
            return PopToIndex(_entries.FindLastIndex(entry => entry.Registration.GUIName == guiName));
        }

        public UIStackChange Close(string guiName, long? id)
        {
            int index = id.HasValue ? _entries.FindLastIndex(entry => entry.Id == id.Value)
                : _entries.FindLastIndex(entry => entry.Registration.GUIName == guiName);

            if (index < 0)
                return null;

            var next = new List<UIEntry>(_entries);
            next.RemoveAt(index);
            return BuildChange(next);
        }

        public UIStackChange CloseAll(string guiName = null)
        {
            var next = guiName == null ? new List<UIEntry>() : _entries.FindAll(entry => entry.Registration.GUIName != guiName);
            return next.Count == _entries.Count ? null : BuildChange(next);
        }

        public void Commit(UIStackChange change)
        {
            _entries = change.NextStack;
            _visible = change.VisiblePages;
        }

        public void Clear()
        {
            _entries.Clear();
            _visible.Clear();
        }

        private UIStackChange Push(UIEntry entry)
        {
            return BuildChange(new List<UIEntry>(_entries) { entry });
        }

        private UIStackChange Replace(UIEntry entry)
        {
            if (Top == null)
                return Push(entry);

            entry.ReturnEntryId ??= Top.ReturnEntryId;
            var next = new List<UIEntry>(_entries);
            next[^1] = entry;
            return BuildChange(next);
        }

        private UIStackChange Reset(UIEntry target)
        {
            var next = new List<UIEntry>(2);
            if (target.Registration.Layer != UILayerType.Base)
            {
                UIEntry basePage = _entries.FindLast(entry => entry.Registration.Layer == UILayerType.Base);
                if (basePage != null)
                    next.Add(basePage);
            }

            next.Add(target);
            return BuildChange(next);
        }

        private UIStackChange PopToIndex(int index)
        {
            return index < 0 ? null : BuildChange(_entries.GetRange(0, index + 1));
        }

        private UIStackChange BuildChange(List<UIEntry> next)
        {
            var closed = _entries.FindAll(entry => !next.Contains(entry));
            closed.Reverse();
            return new UIStackChange(next, GetVisiblePages(next), _visible, closed);
        }

        private static List<UIEntry> GetVisiblePages(List<UIEntry> pages)
        {
            int start = pages.FindLastIndex(entry => entry.Registration.Layer is UILayerType.Base or UILayerType.Middle
                || entry.Registration.CoverMode == UICoverMode.HidePrevious);

            if (start <= 0)
                return pages;

            var visible = pages.GetRange(start, pages.Count - start);
            var boundary = pages[start].Registration;

            // Middle 只露出最近的 Base，跳过中间页面。
            if (boundary.Layer == UILayerType.Middle && boundary.CoverMode != UICoverMode.HidePrevious)
            {
                int baseIndex = pages.FindLastIndex(start - 1, entry => entry.Registration.Layer == UILayerType.Base);
                if (baseIndex >= 0)
                    visible.Insert(0, pages[baseIndex]);
            }

            return visible;
        }
    }
}
