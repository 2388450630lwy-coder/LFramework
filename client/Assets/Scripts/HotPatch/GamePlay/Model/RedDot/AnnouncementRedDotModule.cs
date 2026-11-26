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
            RedDotCtrl ctrl = RedDotCtrl.Instance;
            AnnouncementModel model = AnnouncementModel.Instance;
            if (ctrl == null || model == null)
                return;

            if (evt.ReadItemId != null)
                SetItemRedDot(ctrl, model, evt.ReadItemId, 0);
            else
                SetTabRedDots(ctrl, model);
        }

        private static void SetTabRedDots(RedDotCtrl ctrl, AnnouncementModel model)
        {
            ctrl.ClearNodeRecursive(RedDotPaths.Root_Announcement);
            IReadOnlyList<AnnouncementTabData> tabs = model.GetVisibleTabs();

            for (int tabIndex = 0; tabIndex < tabs.Count; tabIndex++)
            {
                int tabId = tabs[tabIndex].Id;
                ctrl.RegisterDynamicNode(RedDotPaths.Root_Announcement, tabId);

                IReadOnlyList<AnnouncementItemViewData> items = model.GetItems(tabId);
                for (int itemIndex = 0; itemIndex < items.Count; itemIndex++)
                {
                    AnnouncementItemViewData item = items[itemIndex];
                    if (item.ShowRedDot)
                        SetItemRedDot(ctrl, model, item.Id, 1);
                }
            }
        }

        private static void SetItemRedDot(RedDotCtrl ctrl, AnnouncementModel model, string itemId, int count)
        {
            if (!model.TryGetItem(itemId, out AnnouncementItemViewData item))
                return;

            long tabHash = RedDotHash.ComputeDynamic(RedDotPaths.Root_Announcement, item.TabId);
            ctrl.SetRedDot(tabHash, RedDotHash.Compute(item.Id), count);
        }
    }
}
