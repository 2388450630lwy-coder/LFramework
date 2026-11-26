using System.Collections.Generic;
using Game.Core;
using Game.Core.Internal;

namespace Game.GamePlay.Model
{
    internal sealed class AnnouncementRedDotModule : IManagedObject
    {
        public void Init()
        {
            EventManager.Instance.RegisterEvent<AnnouncementDataChangedEvent>(this, OnAnnouncementDataChanged);
        }

        public void Dispose()
        {
            EventManager.Instance?.UnregisterEvent(this);
        }

        private void OnAnnouncementDataChanged(AnnouncementDataChangedEvent evt)
        {
            if (evt.ReadItemId != null)
                SetItemRedDot(evt.ReadItemId, 0);
            else
                SetTabRedDots();
        }

        private void SetTabRedDots()
        {
            RedDotCtrl.Instance.ClearNode(RedDotPaths.Root_Announcement);

            IReadOnlyList<AnnouncementTabData> tabs = AnnouncementModel.Instance.GetVisibleTabs();
            for (int tabIndex = 0; tabIndex < tabs.Count; tabIndex++)
            {
                int tabId = tabs[tabIndex].Id;
                IReadOnlyList<AnnouncementItemViewData> items = AnnouncementModel.Instance.GetItems(tabId);
                for (int itemIndex = 0; itemIndex < items.Count; itemIndex++)
                {
                    AnnouncementItemViewData item = items[itemIndex];
                    if (item.ShowRedDot)
                        SetItemRedDot(item.Id, 1);
                }
            }
        }

        private void SetItemRedDot(string itemId, int count)
        {
            if (!AnnouncementModel.Instance.TryGetItem(itemId, out AnnouncementItemViewData item))
                return;

            long itemKey = RedDotHash.Compute(item.Id);
            RedDotCtrl.Instance.SetRedDot(RedDotPaths.Root_Announcement, count, RedDotType.Normal, item.TabId, itemKey);
        }
    }
}
