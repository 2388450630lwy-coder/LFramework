using System;
using System.Collections.Generic;

namespace Game.Core.UI.Navigation
{
    internal sealed class UINavigationPlan
    {
        private static readonly List<UINavigationEntry> EmptyEntries = new();

        public List<UINavigationEntry> Next { get; }
        public List<UINavigationEntry> Visible { get; }
        public List<UINavigationEntry> Closed { get; }
        public UINavigationEntry Target => Next.Count > 0 ? Next[^1] : null;

        private UINavigationPlan(List<UINavigationEntry> next, List<UINavigationEntry> closed)
        {
            Next = next;
            Visible = ResolveVisible(next);
            Closed = closed;
        }

        public static UINavigationPlan BuildOpen(List<UINavigationEntry> current, UINavigationMode mode, UINavigationEntry candidate)
        {
            int existingIndex = FindExistingSingletonIndex(current, candidate.Registration);
            return mode switch
            {
                UINavigationMode.Push => existingIndex >= 0
                    ? SliceTo(current, existingIndex)
                    : Push(current, candidate),
                UINavigationMode.Replace => existingIndex >= 0
                    ? SliceTo(current, existingIndex)
                    : Replace(current, candidate),
                UINavigationMode.Switch when candidate.Registration.Layer == UILayerType.Middle =>
                    ResetKeepingBase(current, candidate, existingIndex),
                UINavigationMode.Reset => ResetKeepingBase(current, candidate, existingIndex),
                _ => null,
            };
        }

        public static UINavigationPlan BuildBack(List<UINavigationEntry> current)
        {
            if (current.Count < 2)
                return null;

            int targetIndex = ResolveBackTargetIndex(current);
            return SliceTo(current, targetIndex);
        }

        public static UINavigationPlan BuildPopTo(List<UINavigationEntry> current, string guiName, long? entryId)
        {
            int targetIndex = entryId.HasValue ? FindLastId(current, entryId.Value) : FindLastGuiName(current, guiName);
            return SliceTo(current, targetIndex);
        }

        public static UINavigationPlan BuildRemove(List<UINavigationEntry> current, Predicate<UINavigationEntry> matches)
        {
            int removedCount = 0;
            for (int i = 0; i < current.Count; i++)
            {
                if (matches(current[i]))
                    removedCount++;
            }

            if (removedCount == 0)
                return null;

            var next = new List<UINavigationEntry>(current.Count - removedCount);
            var closed = new List<UINavigationEntry>(removedCount);
            for (int i = 0; i < current.Count; i++)
            {
                if (!matches(current[i]))
                    next.Add(current[i]);
            }

            for (int i = current.Count - 1; i >= 0; i--)
            {
                if (matches(current[i]))
                    closed.Add(current[i]);
            }

            return new UINavigationPlan(next, closed);
        }

        private static int FindExistingSingletonIndex(List<UINavigationEntry> current, UIModuleRegistration registration)
        {
            if (registration.InstanceMode != UIInstanceMode.Singleton)
                return -1;

            return FindLastGuiName(current, registration.GUIName);
        }

        private static int ResolveBackTargetIndex(List<UINavigationEntry> current)
        {
            long? returnEntryId = current[^1].ReturnEntryId;
            if (returnEntryId.HasValue)
            {
                int explicitIndex = FindLastId(current, returnEntryId.Value);
                if (explicitIndex >= 0 && explicitIndex < current.Count - 1)
                    return explicitIndex;
            }

            return current.Count - 2;
        }

        private static int FindLastId(List<UINavigationEntry> entries, long entryId)
        {
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                if (entries[i].Id == entryId)
                    return i;
            }

            return -1;
        }

        private static int FindLastGuiName(List<UINavigationEntry> entries, string guiName)
        {
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                if (entries[i].Registration.GUIName == guiName)
                    return i;
            }

            return -1;
        }

        private static List<UINavigationEntry> ResolveVisible(List<UINavigationEntry> stack)
        {
            // 仅显示最近的 Base、其后的最近 Middle 以及边界之后的 Popup；遇到 HidePrevious 时隐藏更下层界面。
            int lastBaseIndex = -1;
            int lastMiddleIndex = -1;
            for (int i = 0; i < stack.Count; i++)
            {
                UILayerType layer = stack[i].Registration.Layer;
                if (layer == UILayerType.Base)
                    lastBaseIndex = i;
                else if (layer == UILayerType.Middle)
                    lastMiddleIndex = i;
            }

            int popupStartIndex = Math.Max(lastBaseIndex, lastMiddleIndex) + 1;
            bool includeBase = lastBaseIndex >= 0;
            bool includeMiddle = lastMiddleIndex > lastBaseIndex;
            int visibleCount = stack.Count - popupStartIndex;
            if (includeBase)
                visibleCount++;
            if (includeMiddle)
                visibleCount++;

            int hidePreviousIndex = -1;
            int visibleIndex = 0;
            if (includeBase && stack[lastBaseIndex].Registration.CoverMode == UICoverMode.HidePrevious)
                hidePreviousIndex = visibleIndex;
            if (includeBase)
                visibleIndex++;

            if (includeMiddle && stack[lastMiddleIndex].Registration.CoverMode == UICoverMode.HidePrevious)
                hidePreviousIndex = visibleIndex;
            if (includeMiddle)
                visibleIndex++;

            for (int i = popupStartIndex; i < stack.Count; i++)
            {
                if (stack[i].Registration.CoverMode == UICoverMode.HidePrevious)
                    hidePreviousIndex = visibleIndex;
                visibleIndex++;
            }

            // 可见序列与栈一致时直接复用，避免再分配。
            if (hidePreviousIndex <= 0 && visibleCount == stack.Count)
                return stack;

            if (hidePreviousIndex > 0)
                visibleCount -= hidePreviousIndex;

            var visible = new List<UINavigationEntry>(visibleCount);
            visibleIndex = 0;
            if (includeBase)
            {
                if (hidePreviousIndex <= 0 || visibleIndex >= hidePreviousIndex)
                    visible.Add(stack[lastBaseIndex]);
                visibleIndex++;
            }

            if (includeMiddle)
            {
                if (hidePreviousIndex <= 0 || visibleIndex >= hidePreviousIndex)
                    visible.Add(stack[lastMiddleIndex]);
                visibleIndex++;
            }

            for (int i = popupStartIndex; i < stack.Count; i++)
            {
                if (hidePreviousIndex <= 0 || visibleIndex >= hidePreviousIndex)
                    visible.Add(stack[i]);
                visibleIndex++;
            }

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

        private static UINavigationPlan Push(List<UINavigationEntry> current, UINavigationEntry candidate)
        {
            var next = new List<UINavigationEntry>(current.Count + 1);
            next.AddRange(current);
            next.Add(candidate);
            return new UINavigationPlan(next, EmptyEntries);
        }

        private static UINavigationPlan Replace(List<UINavigationEntry> current, UINavigationEntry candidate)
        {
            int capacity = current.Count > 0 ? current.Count : 1;
            var next = new List<UINavigationEntry>(capacity);
            next.AddRange(current);
            if (next.Count == 0)
            {
                next.Add(candidate);
                return new UINavigationPlan(next, EmptyEntries);
            }

            UINavigationEntry replaced = next[^1];
            candidate.ReturnEntryId ??= replaced.ReturnEntryId;
            next[^1] = candidate;
            return new UINavigationPlan(next, new List<UINavigationEntry>(1) { replaced });
        }

        private static UINavigationPlan ResetKeepingBase(List<UINavigationEntry> current, UINavigationEntry candidate, int existingIndex)
        {
            UINavigationEntry keptBase = null;
            if (candidate.Registration.Layer != UILayerType.Base)
                keptBase = FindLastBase(current);

            UINavigationEntry keptTarget = existingIndex >= 0 ? current[existingIndex] : candidate;
            int nextCount = keptBase != null ? 2 : 1;
            var next = new List<UINavigationEntry>(nextCount);
            if (keptBase != null)
                next.Add(keptBase);

            next.Add(keptTarget);
            return new UINavigationPlan(next, CollectRemoved(current, keptBase, keptTarget));
        }

        private static UINavigationEntry FindLastBase(List<UINavigationEntry> current)
        {
            for (int i = current.Count - 1; i >= 0; i--)
            {
                if (current[i].Registration.Layer == UILayerType.Base)
                    return current[i];
            }

            return null;
        }

        private static List<UINavigationEntry> CollectRemoved(List<UINavigationEntry> current,
            UINavigationEntry firstKept, UINavigationEntry secondKept)
        {
            int removedCount = 0;
            for (int i = 0; i < current.Count; i++)
            {
                UINavigationEntry entry = current[i];
                if (entry != firstKept && entry != secondKept)
                    removedCount++;
            }

            if (removedCount == 0)
                return EmptyEntries;

            var closed = new List<UINavigationEntry>(removedCount);
            for (int i = current.Count - 1; i >= 0; i--)
            {
                UINavigationEntry entry = current[i];
                if (entry != firstKept && entry != secondKept)
                    closed.Add(entry);
            }

            return closed;
        }
    }
}
