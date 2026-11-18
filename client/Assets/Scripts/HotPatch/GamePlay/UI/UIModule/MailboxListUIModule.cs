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
    public class MailboxListUIModule : BaseUIModule<MailboxListGUI>
    {
        private enum ClaimState
        {
            WatchClaim,
            Claim,
            Claimed,
        }

        private const string MailItemName = "MailItem";
        private const int NoticeTabIndex = 1;
        private const float ListTopInset = 26f;
        private const float ListBottomInset = 30f;
        private const string GemIcon = "ItemIconGemDiamondBlue";

        private static readonly (string Subject, string Time, string Amount, string Icon, ClaimState State)[]
            Messages =
            {
                ("Get compensated for the inspection", "1d 23:58", "100", GemIcon, ClaimState.WatchClaim),
                ("Weekend event reward", "1d 23:58", "300", GemIcon, ClaimState.Claim),
                ("Update Reward", "23:58", "10", "ItemIconEnergyPurple", ClaimState.Claim),
                ("Login Reward", "23:58", "99", "ItemIconBadgeTokenCrown", ClaimState.Claimed),
            };

        private static readonly string[] TabKeys =
        {
            "ui.mailbox.title",
            "ui.mailbox.notice",
        };

        private Transform _listSprites;

        public MailboxListUIModule(string moduleName) : base(moduleName)
        {
        }

        protected override void OnInit()
        {
            _listSprites = rootGUI.Transform.Find("Main/ListSprites");
            LoopListView2 list = rootGUI.LoopListView2MailList;
            list.InitListView(Messages.Length, OnGetItem);
            rootGUI.ObjEmptyState.SetActive(Messages.Length == 0);

            SimpleListView tabs = rootGUI.SimpleListViewTabs;
            tabs.SetRenderer<LocalizedTabRenderer>();
            tabs.DataSource = TabKeys;
        }

        protected override void OnShow()
        {
            AddEventListeners();
            rootGUI.UITabControlTabs.RefreshTabs(false);
            rootGUI.UITabControlTabs.SelectTab(NoticeTabIndex, isCall: false);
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
            rootGUI.BtnClaimAll.SetClick(OnClickUnavailable);
            rootGUI.BtnClose.SetClick(Hide);
            rootGUI.BtnDeleteRead.SetClick(OnClickUnavailable);
            rootGUI.BtnInfo.SetClick(OnClickUnavailable);
            rootGUI.UITabControlTabs.AddSelectListener(OnTabSelected);
        }

        private void RemoveEventListeners()
        {
            rootGUI.BtnClaimAll.RemoveClick(OnClickUnavailable);
            rootGUI.BtnClose.RemoveClick(Hide);
            rootGUI.BtnDeleteRead.RemoveClick(OnClickUnavailable);
            rootGUI.BtnInfo.RemoveClick(OnClickUnavailable);
            rootGUI.UITabControlTabs.RemoveSelectListener(OnTabSelected);
        }

        private void OnTabSelected(UITab tab)
        {
            ResetScrollViews();
        }

        private void ResetScrollViews()
        {
            LoopListView2 list = rootGUI.LoopListView2MailList;
            list.ResetListView();
            list.MovePanelToItemIndex(0, 0f);
        }

private LoopListViewItem2 OnGetItem(LoopListView2 list, int index)
        {
            LoopListViewItem2 item = list.NewListViewItem(MailItemName);
            RectTransform itemRect = item.CachedRectTransform;
            var row = (RectTransform)itemRect.GetChild(0);
            Button watchClaim = row.FindComponent<Button>("WatchClaim");
            Button claim = row.FindComponent<Button>("Claim");
            Button claimed = row.FindComponent<Button>("Claimed");
            if (!item.IsInitHandlerCalled)
            {
                watchClaim.SetClick(OnClickUnavailable);
                claim.SetClick(OnClickUnavailable);
                claimed.SetClick(OnClickUnavailable);
                item.IsInitHandlerCalled = true;
            }

            var message = Messages[index];
            bool isClaimed = message.State == ClaimState.Claimed;
            row.FindComponent<TMP_Text>("TextDescription").text = message.Subject;
            row.FindComponent<TMP_Text>("TextTime").text = message.Time;
            row.FindComponent<TMP_Text>("Reward/Label").text = message.Amount;
            string rewardFrame = isClaimed ? "ItemFrameSquare01Yellow" : "ItemFrameSquare01Navy";
            row.FindComponent<Image>("Reward").sprite = _listSprites.FindComponent<Image>(rewardFrame).sprite;
            row.FindComponent<Image>("Reward/Icon").sprite = _listSprites.FindComponent<Image>(message.Icon).sprite;

            watchClaim.gameObject.SetActive(message.State == ClaimState.WatchClaim);
            claim.gameObject.SetActive(message.State == ClaimState.Claim);
            claimed.gameObject.SetActive(isClaimed);
            row.Find("Dim").gameObject.SetActive(isClaimed);

            float top = index == 0 ? ListTopInset : 0f;
            float bottom = index == Messages.Length - 1 ? ListBottomInset : 0f;
            row.anchoredPosition = new Vector2(0f, -top);
            itemRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, row.rect.height + top + bottom);
            return item;
        }

        private void OnClickUnavailable()
        {
            ToastHelper.InfoKey("ui.common.feature_unavailable");
        }
    }
}
