using Game.Core;
using Game.Core.UI.Module;
using Game.Core.UI.SimpleListView;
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

        public AcheivementUIModule(string moduleName) : base(moduleName)
        {
        }

        protected override void OnInit()
        {
        }

        protected override void AddInitEventListener()
        {
            rootGUI.SimpleListViewTabs.SetSelectChangedListener(OnTabSelected);
        }

        protected override void RemoveInitEventListener()
        {
            rootGUI.SimpleListViewTabs.OnSelectChanged.RemoveListener(OnTabSelected);
        }

        protected override void OnShow()
        {
            RefreshTabs();
            RefreshList(true);
        }

        protected override void OnHide()
        {
        }

        protected override void OnDispose()
        {
        }

        protected override void AddShowEventListener()
        {
            rootGUI.BtnHome.SetClick(OnClickUnavailable);
            rootGUI.BtnBack.SetClick(Hide);
        }

        protected override void RemoveShowEventListener()
        {
            rootGUI.BtnHome.RemoveClick(OnClickUnavailable);
            rootGUI.BtnBack.RemoveClick(Hide);
        }

        private void RefreshTabs()
        {
            rootGUI.SimpleListViewTabs.SetListDataSource<AchievementTabRenderer, string>(AchievementNameKeys);
            rootGUI.SimpleListViewTabs.SelectIndexWithoutNotification(0);
        }

        private void OnTabSelected(int index)
        {
            RefreshList(true);
        }

        private void RefreshList(bool shouldResetPosition)
        {
            LoopGridView grid = rootGUI.LoopGridViewAcheivementList;
            if (grid == null)
                return;

            int itemCount = AchievementNameKeys.Length;
            rootGUI.ObjEmptyState.SetActive(itemCount == 0);
            if (!grid.IsListViewInited)
            {
                grid.InitGridView(itemCount, OnGetAchievementItem);
                return;
            }

            grid.SetListItemCount(itemCount, shouldResetPosition);
            grid.RefreshAllShownItem();
            if (shouldResetPosition && itemCount > 0)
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

        private void OnClickUnavailable()
        {
            ToastHelper.InfoKey(LocalizationKey.UiCommonFeatureUnavailable);
        }

        private sealed class AchievementTabRenderer : SimpleListView.ItemRenderer<string>
        {
            private UITab _tab;
            private LocalizeText _selectedLabel;
            private LocalizeText _normalLabel;

            protected override void OnInit()
            {
                _tab = Transform.GetComponent<UITab>();
                _selectedLabel = Transform.FindComponent<LocalizeText>("Selected/Label");
                _normalLabel = Transform.FindComponent<LocalizeText>("Normal/Label");
                _tab.AddClickListener(OnClick);
            }

            public override void Render(string data, int index)
            {
                _selectedLabel.SetKey(data);
                _normalLabel.SetKey(data);
            }

            protected override void OnSelectedChanged(bool isSelected)
            {
                _tab.SetSelect(isSelected);
            }

            public override void Dispose()
            {
                _tab.RemoveClickListener(OnClick);
                base.Dispose();
            }

            private void OnClick(UITab tab)
            {
                DoSelect();
            }
        }
    }
}
