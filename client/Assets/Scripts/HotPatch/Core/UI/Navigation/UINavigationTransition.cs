using System;
using System.Collections.Generic;
using Game.Core.UI.Module;

namespace Game.Core.UI.Navigation
{
    internal sealed class UINavigationTransition
    {
        private readonly Dictionary<UINavigationEntry, object> _capturedStates = new();
        private readonly Action<IUIModule> _refreshArgs;
        private bool _hasRefreshed;

        public UINavigationPlan Plan { get; }
        public UINavigationEntry Prepared { get; }
        public List<UINavigationEntry> Suspended { get; }
        public List<UINavigationEntry> Revealed { get; }
        public List<UINavigationEntry> Hidden { get; }

        public UINavigationTransition(UINavigationPlan plan, List<UINavigationEntry> current, UINavigationEntry prepared, Action<IUIModule> refreshArgs)
        {
            Plan = plan;
            Prepared = prepared;
            _refreshArgs = prepared == null ? refreshArgs : null;
            Hidden = current.FindAll(entry => entry.Module.IsShown && !plan.Visible.Contains(entry));
            Suspended = Hidden.FindAll(entry => !plan.Closed.Contains(entry));
            Revealed = plan.Visible.FindAll(entry => !entry.Module.IsShown);
        }

        public void CaptureStates()
        {
            foreach (UINavigationEntry entry in Suspended)
                _capturedStates.Add(entry, entry.Module.CaptureNavigationState());

            if (_refreshArgs != null)
                _capturedStates.Add(Plan.Target, Plan.Target.Module.CaptureNavigationState());
        }

        public void RefreshTargetIfNeeded()
        {
            if (_refreshArgs == null)
                return;

            _hasRefreshed = true;
            Plan.Target.Module.ReShow(_refreshArgs);
        }

        public void Commit()
        {
            foreach (UINavigationEntry entry in Suspended)
                entry.SavedState = _capturedStates[entry];

            if (_hasRefreshed)
                Plan.Target.ApplyArgs = _refreshArgs;
        }

        public void Rollback()
        {
            if (_hasRefreshed)
            {
                Plan.Target.Module.ReShow(Plan.Target.ApplyArgs);
                Plan.Target.Module.RestoreNavigationState(_capturedStates[Plan.Target]);
            }

            foreach (UINavigationEntry entry in Revealed)
            {
                if (entry != Prepared && entry.Module.IsShown)
                    entry.Module.Suspend();
            }

            foreach (UINavigationEntry entry in Suspended)
            {
                if (!entry.Module.IsShown)
                    entry.Module.Resume(_capturedStates[entry]);
            }
        }

        public List<UINavigationEntry> CollectShownEntries()
        {
            if (_hasRefreshed && !Revealed.Contains(Plan.Target))
                return new List<UINavigationEntry>(Revealed) { Plan.Target };

            return Revealed;
        }
    }
}
