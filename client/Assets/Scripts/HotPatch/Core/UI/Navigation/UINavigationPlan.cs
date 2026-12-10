using System;
using System.Collections.Generic;

namespace Game.Core.UI.Navigation
{
    internal sealed class UINavigationPlan
    {
        public List<UINavigationEntry> Next { get; }
        public List<UINavigationEntry> Visible { get; }
        public List<UINavigationEntry> Closed { get; }
        public UINavigationEntry Target => Next.Count > 0 ? Next[^1] : null;

        private UINavigationPlan(List<UINavigationEntry> current, List<UINavigationEntry> next)
        {
            Next = next;
            Visible = ResolveVisible(next);
            Closed = current.FindAll(entry => !next.Contains(entry));
            Closed.Reverse();
        }

        public static UINavigationPlan BuildOpen(List<UINavigationEntry> current, UINavigationMode mode,
            UINavigationEntry candidate)
        {
            int existingIndex = FindExistingSingletonIndex(current, candidate.Route);
            return mode switch
            {
                UINavigationMode.Push => existingIndex >= 0
                    ? SliceTo(current, existingIndex)
                    : Push(current, candidate),
                UINavigationMode.Replace => existingIndex >= 0
                    ? SliceTo(current, existingIndex)
                    : Replace(current, candidate),
                UINavigationMode.Switch when candidate.Route.Layer == UILayerType.Middle =>
                    ResetKeepingBase(current, candidate, existingIndex),
                UINavigationMode.Reset =>
                    ResetKeepingBase(current, candidate, existingIndex),
                _ => null,
            };
        }

        public static UINavigationPlan BuildBack(List<UINavigationEntry> current)
        {
            if (current.Count < 2 || !current[^1].Route.CanBack)
                return null;

            int targetIndex = ResolveBackTargetIndex(current);
            return SliceTo(current, targetIndex);
        }

        public static UINavigationPlan BuildPopToRoute(List<UINavigationEntry> current, string routeId)
        {
            int targetIndex = current.FindLastIndex(entry => entry.Route.Id == routeId);
            return SliceTo(current, targetIndex);
        }

        public static UINavigationPlan BuildPopToEntry(List<UINavigationEntry> current, long entryId)
        {
            int targetIndex = current.FindLastIndex(entry => entry.Id == entryId);
            return SliceTo(current, targetIndex);
        }

        public static UINavigationPlan BuildRemove(List<UINavigationEntry> current,
            Predicate<UINavigationEntry> matches)
        {
            var next = current.FindAll(entry => !matches(entry));
            return next.Count == current.Count ? null : new UINavigationPlan(current, next);
        }

        private static int FindExistingSingletonIndex(List<UINavigationEntry> current, UIRoute route)
        {
            if (route.InstanceMode != UIInstanceMode.Singleton)
                return -1;

            return current.FindLastIndex(entry => entry.Route.Id == route.Id);
        }

        private static int ResolveBackTargetIndex(List<UINavigationEntry> current)
        {
            long? returnEntryId = current[^1].ReturnEntryId;
            if (returnEntryId.HasValue)
            {
                int explicitIndex = current.FindLastIndex(entry => entry.Id == returnEntryId.Value);
                if (explicitIndex >= 0 && explicitIndex < current.Count - 1)
                    return explicitIndex;
            }

            return current.Count - 2;
        }

        private static List<UINavigationEntry> ResolveVisible(List<UINavigationEntry> stack)
        {
            // 仅显示最近的 Base、其后的最近 Middle 以及边界之后的 Popup；遇到 HidePrevious 时隐藏更下层界面。
            int lastBaseIndex = stack.FindLastIndex(entry => entry.Route.Layer == UILayerType.Base);
            int lastMiddleIndex = stack.FindLastIndex(entry => entry.Route.Layer == UILayerType.Middle);
            int popupStartIndex = Math.Max(lastBaseIndex, lastMiddleIndex) + 1;

            var visible = new List<UINavigationEntry>();
            if (lastBaseIndex >= 0)
                visible.Add(stack[lastBaseIndex]);

            if (lastMiddleIndex > lastBaseIndex)
                visible.Add(stack[lastMiddleIndex]);

            for (int i = popupStartIndex; i < stack.Count; i++)
                visible.Add(stack[i]);

            int hidePreviousIndex = visible.FindLastIndex(entry => entry.Route.CoverMode == UICoverMode.HidePrevious);
            if (hidePreviousIndex > 0)
                visible.RemoveRange(0, hidePreviousIndex);

            return visible;
        }

        private static UINavigationPlan SliceTo(List<UINavigationEntry> current, int targetIndex)
        {
            if (targetIndex < 0)
                return null;

            return new UINavigationPlan(current, current.GetRange(0, targetIndex + 1));
        }

        private static UINavigationPlan Push(List<UINavigationEntry> current, UINavigationEntry candidate)
        {
            var next = new List<UINavigationEntry>(current) { candidate };
            return new UINavigationPlan(current, next);
        }

        private static UINavigationPlan Replace(List<UINavigationEntry> current, UINavigationEntry candidate)
        {
            var next = new List<UINavigationEntry>(current);
            if (next.Count > 0)
            {
                candidate.ReturnEntryId ??= next[^1].ReturnEntryId;
                next[^1] = candidate;
            }
            else
            {
                next.Add(candidate);
            }

            return new UINavigationPlan(current, next);
        }

        private static UINavigationPlan ResetKeepingBase(List<UINavigationEntry> current, UINavigationEntry candidate,
            int existingIndex)
        {
            var next = new List<UINavigationEntry>();
            if (candidate.Route.Layer != UILayerType.Base)
            {
                UINavigationEntry baseEntry = current.FindLast(entry => entry.Route.Layer == UILayerType.Base);
                if (baseEntry != null)
                    next.Add(baseEntry);
            }

            next.Add(existingIndex >= 0 ? current[existingIndex] : candidate);
            return new UINavigationPlan(current, next);
        }
    }
}
