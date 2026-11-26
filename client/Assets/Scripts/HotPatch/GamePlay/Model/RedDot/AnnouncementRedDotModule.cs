using System.Collections.Generic;
using Game.Core;
using Game.Core.Internal;

namespace Game.GamePlay.Model
{
    internal sealed class AnnouncementRedDotModule : IManagedObject
    {
        public void Init()
        {
            EventManager.Instance.RegisterEvent<AnnouncementDataChangedEvent>(this, OnAnnouncementDataChanged, priority: 1);
        }

        public void Dispose()
        {
            EventManager.Instance?.UnregisterEvent(this);
        }

        private void OnAnnouncementDataChanged(AnnouncementDataChangedEvent evt)
        {
            RedDotCtrl ctrl = RedDotCtrl.Instance;
            AnnouncementModel model = AnnouncementModel.Instance;
            if (ctrl == null || model == null)
                return;

            if (evt.ReadItemId != null)
            {
                if (model.TryGetItem(evt.ReadItemId, out AnnouncementItemViewData item))
                {
                    long tabHash = RedDotHash.ComputeDynamic(RedDotPaths.Root_Announcement, item.TabId);
                    ctrl.SetRedDot(tabHash, RedDotHash.Compute(item.Id), 0);
                }

                return;
            }

            ctrl.ClearNodeRecursive(RedDotPaths.Root_Announcement);
            IReadOnlyList<AnnouncementTabData> tabs = model.GetVisibleTabs();
            for (int tabIndex = 0; tabIndex < tabs.Count; tabIndex++)
            {
                int tabId = tabs[tabIndex].Id;
                ctrl.RegisterDynamicNode(RedDotPaths.Root_Announcement, tabId);
                long tabHash = RedDotHash.ComputeDynamic(RedDotPaths.Root_Announcement, tabId);
                IReadOnlyList<AnnouncementItemViewData> items = model.GetItems(tabId);
                for (int itemIndex = 0; itemIndex < items.Count; itemIndex++)
                {
                    AnnouncementItemViewData item = items[itemIndex];
                    if (item.ShowRedDot)
                        ctrl.SetRedDot(tabHash, RedDotHash.Compute(item.Id), 1);
                }
            }
        }
    }
}
