using System.Collections.Generic;
using Game.Core.UI.Module;
using Game.Core.UI.Navigation;

namespace Game.Core
{
    public sealed partial class UIManager
    {
        internal void CollectDebugRows(List<(string Label, string Value)> rows)
        {
            rows.Add(("Mask owner", _maskOwner?.Registration.GUIName ?? "-"));
            rows.Add(("Blocking overlay", BlockingOverlay?.Registration.GUIName ?? "-"));
            rows.Add(("Navigation requests", _navigationRequests.Count.ToString()));

            var tracked = new HashSet<IUIModule>();
            rows.Add(("Navigation stack", null));
            foreach (UINavigationEntry entry in _navigationEntries)
                AddEntryRows(rows, tracked, entry, entry.Module.IsShown ? "Visible" : "Suspended");

            rows.Add(("Free", null));
            foreach (FreeEntry overlay in _freeEntries)
                AddEntryRows(rows, tracked, overlay, overlay.IsVisible ? "Visible" : "Loading");

            rows.Add(("Loading / queued", null));
            foreach (NavigationRequest request in _navigationRequests)
            {
                UINavigationEntry entry = request.Candidate;
                if (entry == null || tracked.Contains(entry.Module))
                    continue;

                string state = entry.Module == null ? "Queued" : "Loading";
                AddEntryRows(rows, tracked, entry, request.IsCanceled ? "Canceled" : state);
            }

            AddPoolRows(rows, tracked);
            foreach (var pair in _instances)
            {
                if (!tracked.Contains(pair.Key))
                    rows.Add(("Untracked instance", pair.Value.GUIName));
            }
        }

        private static void AddEntryRows(List<(string Label, string Value)> rows, HashSet<IUIModule> tracked,
            UINavigationEntry entry, string state)
        {
            IUIModule module = entry.Module;
            rows.Add(($"#{entry.Id} {entry.Registration.GUIName}", $"{entry.Registration.Layer} · {state}"));
            if (module == null)
                return;

            tracked.Add(module);
            if (!module.IsLoaded)
                return;

            string input = module.IsInputBlocked ? "Blocked" : "Enabled";
            string parent = module.ViewTransform.parent?.name;
            rows.Add(("    Parent / input", $"{parent} · {input} · Listening {module.IsListening}"));
            if (module.SubModules == null)
                return;

            foreach (ISubUIModule child in module.SubModules)
            {
                string visibility = child.IsShown ? "Visible" : "Hidden";
                rows.Add(("    " + child.GetType().Name, child.IsLoading ? "Loading" : visibility));
            }
        }

        private void AddPoolRows(List<(string Label, string Value)> rows, HashSet<IUIModule> tracked)
        {
            var secondsByTimerId = new Dictionary<int, float>();
            if (_poolTimerIds.Count > 0 && TimerManager.Instance != null)
            {
                foreach (TimerInfo timer in TimerManager.Instance.GetTimerSnapshot())
                    secondsByTimerId[timer.Id] = timer.RemainingTime;
            }

            rows.Add(("Pool", null));
            foreach (var registration in _registrations.Values)
            {
                foreach (IUIModule module in registration.IdleModules)
                {
                    tracked.Add(module);
                    string expiry = "Retained";
                    if (_poolTimerIds.TryGetValue(module, out int id)
                        && secondsByTimerId.TryGetValue(id, out float seconds))
                        expiry = $"{seconds:F1}s";

                    rows.Add((registration.GUIName, module.IsPlayingExitAnim ? $"Exiting · {expiry}" : expiry));
                }
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal void ClearIdlePool()
        {
            var idle = new List<IUIModule>();
            foreach (var registration in _registrations.Values)
            {
                foreach (IUIModule module in registration.IdleModules)
                {
                    if (!module.IsPlayingExitAnim)
                        idle.Add(module);
                }
            }

            foreach (IUIModule module in idle)
                DisposeModule(module);
        }
#endif
    }
}
