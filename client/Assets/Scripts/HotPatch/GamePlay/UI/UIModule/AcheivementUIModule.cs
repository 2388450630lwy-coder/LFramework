using System.Collections.Generic;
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
            rootGUI.SimpleListViewTabs.SetListRenderer<AchievementTabRenderer>();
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
            rootGUI.BtnAddCoin.SetClick(OnClickUnavailable);
            rootGUI.BtnAddEnergy.SetClick(OnClickUnavailable);
            rootGUI.BtnAddGemDiamond.SetClick(OnClickUnavailable);
            rootGUI.BtnAddGemTriangle.SetClick(OnClickUnavailable);
            rootGUI.BtnHome.SetClick(OnClickUnavailable);
            rootGUI.BtnBack.SetClick(Hide);
        }

        protected override void RemoveShowEventListener()
        {
            rootGUI.BtnAddCoin.RemoveClick(OnClickUnavailable);
            rootGUI.BtnAddEnergy.RemoveClick(OnClickUnavailable);
            rootGUI.BtnAddGemDiamond.RemoveClick(OnClickUnavailable);
            rootGUI.BtnAddGemTriangle.RemoveClick(OnClickUnavailable);
            rootGUI.BtnHome.RemoveClick(OnClickUnavailable);
            rootGUI.BtnBack.RemoveClick(Hide);
        }

        private void RefreshTabs()
        {
            rootGUI.SimpleListViewTabs.SetListDataSource(new List<string>(AchievementNameKeys));
            rootGUI.SimpleListViewTabs.SelectIndexWithoutNotification(0);
        }

        private void OnTabSelected(int index, SimpleListView.BaseItemRenderer renderer)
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

        private sealed class AchievementTabRenderer : SimpleListView.BaseItemRenderer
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

            public override void Render(object data, int index)
            {
                if (data is not string key)
                    return;

                _selectedLabel.SetKey(key, _selectedLabel.isActiveAndEnabled);
                _normalLabel.SetKey(key, _normalLabel.isActiveAndEnabled);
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
