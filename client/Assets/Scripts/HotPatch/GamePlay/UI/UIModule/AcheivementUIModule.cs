using Game.Core;
using Game.Core.UI.Module;
using SuperScrollView;
using UIComponents;
using UnityEngine;

namespace Game.GamePlay.UI
{
    public class AcheivementUIModule : BaseUIModule<AcheivementGUI>
    {
        private const string ItemPrefabName = "AcheivementItem";

        private static readonly string[] AchievementNameKeys =
        {
            "ui.achievement.kingdom_guardian",
            "ui.achievement.influencer",
            "ui.achievement.forest_ruler",
            "ui.achievement.five_star",
            "ui.achievement.researcher",
            "ui.achievement.trade_king",
            "ui.achievement.brave_adventurer",
        };

        public AcheivementUIModule(string guiName) : base(guiName)
        {
        }

        protected override void OnShow()
        {
            RefreshTabs();
            RefreshList();
        }

        protected override void AddShowEventListener()
        {
            _rootGUI.BtnBack.SetClick(Hide);
            _rootGUI.SimpleListViewTabs.SetSelectChangedListener(OnTabSelected);
        }

        protected override void RemoveShowEventListener()
        {
            _rootGUI.BtnBack.RemoveClick(Hide);
            _rootGUI.SimpleListViewTabs.OnSelectChanged.RemoveListener(OnTabSelected);
        }

        private void RefreshTabs()
        {
            _rootGUI.SimpleListViewTabs.SetListDataSource<AchievementTabRenderer, string>(AchievementNameKeys);
            _rootGUI.SimpleListViewTabs.SelectIndexWithoutNotification(0);
        }

        private void OnTabSelected(int index)
        {
            RefreshList();
        }

        private void RefreshList()
        {
            LoopGridView grid = _rootGUI.LoopGridViewAcheivementList;
            if (grid == null)
                return;

            int itemCount = AchievementNameKeys.Length;
            _rootGUI.ObjEmptyState.SetActive(itemCount == 0);
            if (!grid.IsListViewInited)
            {
                grid.InitGridView(itemCount, OnGetAchievementItem);
                return;
            }

            grid.SetListItemCount(itemCount, true);
            grid.RefreshAllShownItem();
            if (itemCount > 0)
                grid.MovePanelToItemByRowColumn(0, 0);
        }

        private LoopGridViewItem OnGetAchievementItem(LoopGridView grid, int itemIndex, int row, int column)
        {
            LoopGridViewItem item = grid.NewListViewItem(ItemPrefabName);
            if (item == null)
                return null;

            if (!item.IsInitHandlerCalled)
            {
                item.IsInitHandlerCalled = true;
                Transform nameTransform = item.transform.Find("Active/Name");
                if (nameTransform != null)
                    item.UserObjectData = nameTransform.GetComponent<LocalizeText>();
            }

            if (item.UserObjectData is LocalizeText nameText
                && itemIndex >= 0 && itemIndex < AchievementNameKeys.Length)
                nameText.SetKey(AchievementNameKeys[itemIndex]);

            return item;
        }

        private sealed class AchievementTabRenderer : LocalizedTabRenderer
        {
            private UITab _tab;

            protected override void OnInit()
            {
                base.OnInit();
                _tab = Transform.GetComponent<UITab>();
                _tab.AddClickListener(OnClick);
            }

            protected override void OnSelectedChanged(bool isSelected)
            {
                _tab.SetSelect(isSelected);
            }

            protected override void OnDispose()
            {
                _tab.RemoveClickListener(OnClick);
            }

            private void OnClick(UITab tab)
            {
                DoSelect();
            }
        }
    }
}
