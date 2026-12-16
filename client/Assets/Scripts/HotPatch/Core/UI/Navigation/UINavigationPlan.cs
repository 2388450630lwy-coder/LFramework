using System;
using System.Collections.Generic;

namespace Game.Core.UI.Navigation
{
    /// <summary>
    /// 只计算下一份导航栈和页面可见性。栈与可见列表从底到顶，关闭列表从顶到底。
    /// </summary>
    internal sealed class UINavigationPlan
    {
        private static readonly List<UINavigationEntry> EmptyEntries = new();

        public List<UINavigationEntry> NextStack { get; }
        public List<UINavigationEntry> VisibleEntries { get; }
        public List<UINavigationEntry> ClosedEntries { get; }
        public UINavigationEntry TopEntry => NextStack.Count > 0 ? NextStack[^1] : null;

        private UINavigationPlan(List<UINavigationEntry> next, List<UINavigationEntry> closed)
        {
            NextStack = next;
            VisibleEntries = ResolveVisible(next);
            ClosedEntries = closed;
        }

        public static UINavigationPlan BuildOpen(List<UINavigationEntry> current, UINavigationMode mode,
            UINavigationEntry candidate)
        {
            UIModuleRegistration registration = candidate.Registration;
            int existingIndex = registration.IsSingleton
                ? current.FindLastIndex(entry => entry.Registration.GUIName == registration.GUIName)
                : -1;

            switch (mode)
            {
                case UINavigationMode.Push:
                case UINavigationMode.Replace:
                    if (existingIndex >= 0)
                        return SliceTo(current, existingIndex);

                    return PushOrReplace(current, candidate, shouldReplace: mode == UINavigationMode.Replace);

                case UINavigationMode.Switch when registration.Layer == UILayerType.Middle:
                case UINavigationMode.Reset:
                    UINavigationEntry target = existingIndex >= 0 ? current[existingIndex] : candidate;
                    return ResetKeepingBase(current, target);

                default:
                    return null;
            }
        }

        public static UINavigationPlan BuildBack(List<UINavigationEntry> current)
        {
            if (current.Count < 2)
                return null;

            int topIndex = current.Count - 1;
            if (current[topIndex].ReturnEntryId is long returnId)
            {
                int returnIndex = current.FindLastIndex(entry => entry.Id == returnId);
                if (returnIndex >= 0 && returnIndex < topIndex)
                    return SliceTo(current, returnIndex);
            }

            // 指定的返回页可能已被关闭，此时仍允许逐层返回。
            return SliceTo(current, topIndex - 1);
        }

        public static UINavigationPlan BuildPopTo(List<UINavigationEntry> current, string guiName, long? entryId)
        {
            int index = entryId.HasValue
                ? current.FindLastIndex(entry => entry.Id == entryId.Value)
                : current.FindLastIndex(entry => entry.Registration.GUIName == guiName);
            return SliceTo(current, index);
        }

        public static UINavigationPlan BuildRemove(List<UINavigationEntry> current,
            Predicate<UINavigationEntry> matches, bool lastOnly = false)
        {
            int firstMatch = lastOnly ? current.FindLastIndex(matches) : current.FindIndex(matches);
            if (firstMatch < 0)
                return null;

            var next = current.GetRange(0, firstMatch);
            var closed = new List<UINavigationEntry> { current[firstMatch] };
            for (int i = firstMatch + 1; i < current.Count; i++)
            {
                if (!lastOnly && matches(current[i]))
                    closed.Add(current[i]);
                else
                    next.Add(current[i]);
            }

            closed.Reverse();
            return new UINavigationPlan(next, closed);
        }

        private static List<UINavigationEntry> ResolveVisible(List<UINavigationEntry> stack)
        {
            int rangeStart = stack.FindLastIndex(entry =>
                entry.Registration.Layer is UILayerType.Base or UILayerType.Middle
                || entry.Registration.CoverMode == UICoverMode.HidePrevious);
            if (rangeStart <= 0)
                return stack;

            // Middle 可以露出最近的 Base，但不能露出两者之间的旧页面。
            UIModuleRegistration boundary = stack[rangeStart].Registration;
            int baseIndex = -1;
            if (boundary.Layer == UILayerType.Middle && boundary.CoverMode != UICoverMode.HidePrevious)
                baseIndex = stack.FindLastIndex(rangeStart - 1, entry => entry.Registration.Layer == UILayerType.Base);

            int rangeCount = stack.Count - rangeStart;
            if (baseIndex < 0)
                return stack.GetRange(rangeStart, rangeCount);

            int visibleCount = rangeCount + 1;
            if (visibleCount == stack.Count)
                return stack;

            var visible = new List<UINavigationEntry>(visibleCount) { stack[baseIndex] };
            for (int i = rangeStart; i < stack.Count; i++)
                visible.Add(stack[i]);

            return visible;
        }

        private static UINavigationPlan SliceTo(List<UINavigationEntry> current, int targetIndex)
        {
            if (targetIndex < 0)
                return null;

            if (targetIndex == current.Count - 1)
                return new UINavigationPlan(current, EmptyEntries);

            var next = current.GetRange(0, targetIndex + 1);
            var closed = new List<UINavigationEntry>(current.Count - next.Count);
            for (int i = current.Count - 1; i > targetIndex; i--)
                closed.Add(current[i]);

            return new UINavigationPlan(next, closed);
        }

        private static UINavigationPlan PushOrReplace(List<UINavigationEntry> current, UINavigationEntry candidate,
            bool shouldReplace)
        {
            var next = new List<UINavigationEntry>(current.Count + 1);
            next.AddRange(current);
            if (!shouldReplace || next.Count == 0)
            {
                next.Add(candidate);
                return new UINavigationPlan(next, EmptyEntries);
            }

            UINavigationEntry replaced = next[^1];
            // 替换栈顶时沿用原页面的返回目标，除非调用方指定了新目标。
            candidate.ReturnEntryId ??= replaced.ReturnEntryId;
            next[^1] = candidate;
            return new UINavigationPlan(next, new List<UINavigationEntry> { replaced });
        }

        private static UINavigationPlan ResetKeepingBase(List<UINavigationEntry> current, UINavigationEntry target)
        {
            UINavigationEntry keptBase = target.Registration.Layer == UILayerType.Base
                ? null
                : current.FindLast(entry => entry.Registration.Layer == UILayerType.Base);
            var next = new List<UINavigationEntry>(2);
            if (keptBase != null)
                next.Add(keptBase);

            next.Add(target);
            var closed = current.FindAll(entry => entry != keptBase && entry != target);
            closed.Reverse();
            return new UINavigationPlan(next, closed);
        }
    }
}
