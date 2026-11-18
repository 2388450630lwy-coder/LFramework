using Game.Core;
using Game.Core.UI.Module;
using Game.Core.UI.SimpleListView;
using SuperScrollView;
using TMPro;
using UIComponents;
using UnityEngine;
using UnityEngine.UI;

namespace Game.GamePlay.UI
{
    public class MissionUIModule : BaseUIModule<MissionGUI>
    {
        private enum MissionState
        {
            Claimable,
            Ad,
            InProgress,
            Claimed,
        }

        private const string MissionItemName = "MissionItem";
        private const int WeeklyTabIndex = 1;
        private const float ListTopInset = 18f;
        private const float ListBottomInset = 200f;
        private const string NavyFrame = "ItemFrameSquare01Navy";

        private static readonly (string Description, string Amount, string Frame, string Icon, string ProgressLabel,
            float Progress, MissionState State)[] Missions =
        {
            ("Daily Log in", "300", NavyFrame, "ItemIconGemDiamondBlue", "", 1f, MissionState.Claimable),
            ("Watch 3 Ads(optional)", "10", NavyFrame, "ItemIconScroll", "1/3", 0.333f, MissionState.Ad),
            ("Defeat Monsters", "1", NavyFrame, "ItemIconEnergyPurple", "28/500", 0.749f, MissionState.InProgress),
            ("Clear a Daily Dungeon", "99", "ItemFrameSquare01Gray", "ItemIconKeyBronze", "1/3",
                0.351f, MissionState.InProgress),
            ("Use Skill", "99", "ItemFrameSquare01Yellow", "ItemIconBadgeTokenCrown", "26/30",
                0.785f, MissionState.InProgress),
            ("Summon Hero", "99", "ItemFrameSquare01Green", "ItemIconGemTriangleGreen", "0/2",
                0f, MissionState.InProgress),
            ("Summon Hero", "3", NavyFrame, "ItemIconGearHammer", "25/25", 1f, MissionState.Claimed),
            ("USE Item", "99", "ItemFrameSquare01Red", "ItemIconGemStoneRed", "25/25", 1f, MissionState.Claimed),
        };

        private static readonly string[] TabKeys =
        {
            "ui.mission.daily",
            "ui.mission.weekly",
            "ui.achievement.title",
        };

        private Transform _listSprites;

        public MissionUIModule(string moduleName) : base(moduleName)
        {
        }

        protected override void OnInit()
        {
            _listSprites = rootGUI.Transform.Find("Main/ListSprites");
            LoopListView2 list = rootGUI.LoopListView2MissionList;
            list.InitListView(Missions.Length, OnGetItem);
            rootGUI.ObjEmptyState.SetActive(Missions.Length == 0);

            SimpleListView tabs = rootGUI.SimpleListViewTabs;
            tabs.SetRenderer<LocalizedTabRenderer>();
            tabs.DataSource = TabKeys;
        }

        protected override void OnShow()
        {
            AddEventListeners();
            rootGUI.UITabControlTabs.RefreshTabs(false);
            rootGUI.UITabControlTabs.SelectTab(WeeklyTabIndex, isCall: false);
            ResetScrollViews();
        }

        protected override void OnHide()
        {
            RemoveEventListeners();
        }

        protected override void OnDispose()
        {
            RemoveEventListeners();
        }

        private void AddEventListeners()
        {
            rootGUI.BtnAddCoin.SetClick(OnClickUnavailable);
            rootGUI.BtnAddEnergy.SetClick(OnClickUnavailable);
            rootGUI.BtnAddGemDiamond.SetClick(OnClickUnavailable);
            rootGUI.BtnAddGemTriangle.SetClick(OnClickUnavailable);
            rootGUI.BtnBack.SetClick(Hide);
            rootGUI.BtnInfo.SetClick(OnClickUnavailable);
            rootGUI.UITabControlTabs.AddSelectListener(OnTabSelected);
        }

        private void RemoveEventListeners()
        {
            rootGUI.BtnAddCoin.RemoveClick(OnClickUnavailable);
            rootGUI.BtnAddEnergy.RemoveClick(OnClickUnavailable);
            rootGUI.BtnAddGemDiamond.RemoveClick(OnClickUnavailable);
            rootGUI.BtnAddGemTriangle.RemoveClick(OnClickUnavailable);
            rootGUI.BtnBack.RemoveClick(Hide);
            rootGUI.BtnInfo.RemoveClick(OnClickUnavailable);
            rootGUI.UITabControlTabs.RemoveSelectListener(OnTabSelected);
        }

        private void OnTabSelected(UITab tab)
        {
            ResetScrollViews();
        }

        private void ResetScrollViews()
        {
            LoopListView2 list = rootGUI.LoopListView2MissionList;
            list.ResetListView();
            list.MovePanelToItemIndex(0, 0f);
        }

private LoopListViewItem2 OnGetItem(LoopListView2 list, int index)
        {
            LoopListViewItem2 item = list.NewListViewItem(MissionItemName);
            RectTransform itemRect = item.CachedRectTransform;
            var row = (RectTransform)itemRect.GetChild(0);
            if (!item.IsInitHandlerCalled)
            {
                row.FindComponent<Button>("Go").SetClick(OnClickUnavailable);
                row.FindComponent<Button>("Claim").SetClick(OnClickUnavailable);
                row.FindComponent<Button>("Watch").SetClick(OnClickUnavailable);
                item.IsInitHandlerCalled = true;
            }

            RenderMission(row, index);
            float top = index == 0 ? ListTopInset : 0f;
            float bottom = index == Missions.Length - 1 ? ListBottomInset : 0f;
            row.anchoredPosition = new Vector2(0f, -top);
            itemRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, row.rect.height + top + bottom);
            return item;
        }

        private void RenderMission(Transform row, int index)
        {
            var mission = Missions[index];
            bool isClaimable = mission.State == MissionState.Claimable;
            bool isAd = mission.State == MissionState.Ad;
            bool isClaimed = mission.State == MissionState.Claimed;

            TMP_Text label = row.FindComponent<TMP_Text>("TextDescription");
            label.text = mission.Description;
            label.color = isClaimable ? Color.white : new Color32(206, 211, 251, 255);
            row.FindComponent<TMP_Text>("Reward/Label").text = mission.Amount;
            row.FindComponent<Image>("Reward").sprite = _listSprites.FindComponent<Image>(mission.Frame).sprite;
            row.FindComponent<Image>("Reward/Icon").sprite = _listSprites.FindComponent<Image>(mission.Icon).sprite;

            Slider progress = row.FindComponent<Slider>("Progress");
            progress.SetValueWithoutNotify(mission.Progress);
            progress.transform.FindComponent<TMP_Text>("Label").text = mission.ProgressLabel;
            progress.gameObject.SetActive(!isClaimable);
            row.Find("CompletedProgress").gameObject.SetActive(isClaimable);

            row.Find("NormalBg").gameObject.SetActive(!isClaimable && !isAd);
            row.Find("ClaimableBg").gameObject.SetActive(isClaimable);
            row.Find("AdBg").gameObject.SetActive(isAd);
            row.Find("Claim").gameObject.SetActive(isClaimable);
            row.Find("Watch").gameObject.SetActive(isAd);
            row.Find("Go").gameObject.SetActive(mission.State == MissionState.InProgress);
            row.Find("Check").gameObject.SetActive(isClaimed);
            row.Find("Dim").gameObject.SetActive(isClaimed);
        }

        private void OnClickUnavailable()
        {
            ToastHelper.InfoKey("ui.common.feature_unavailable");
        }
    }
}
