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
    public class RankingUIModule : BaseUIModule<RankingGUI>
    {
        private const string RankingItemName = "RankingItem";
        private const int FirstRank = 4;
        private const int ClanTabIndex = 1;
        private const float ListTopInset = 2f;
        private const float ListBottomInset = 50f;
        private const string NoClan = "No Clan";
        private const string DefaultProfile = "ProfileFrame01Nomal";
        private const string EmptyProfile = "ProfileFrame01Empty";
        private const string GreenProfile = "ProfileFrame01BorderDecoGreen";
        private const string EmptyClanIcon = "IconGuild02Empty";

        private static readonly (string Name, string Clan, string Trophies, string Profile, string Icon)[] Rankings =
        {
            ("BigBoom", "Fantasy Hero", "5402", DefaultProfile, "IconGuild021"),
            ("DragonCake", "Player No.1", "5398", "ProfileFrame01BorderDecoGold", "IconGuild022"),
            ("Sleepless", NoClan, "5311", EmptyProfile, EmptyClanIcon),
            ("youngblood", NoClan, "5276", DefaultProfile, EmptyClanIcon),
            ("king", NoClan, "5209", "ProfileFrame01BorderDecoHalloween", EmptyClanIcon),
            ("astro", "muffinmouth", "5180", GreenProfile, "IconGuild023"),
            ("shalby", NoClan, "5037", "ProfileFrame01BorderDecoRed", EmptyClanIcon),
        };

        private static readonly string[] TabKeys =
        {
            "ui.common.global",
            "ui.lobby.clan",
        };

        private Transform _listSprites;

        public RankingUIModule(string moduleName) : base(moduleName)
        {
        }

        protected override void OnInit()
        {
            _listSprites = rootGUI.Transform.Find("Main/ListSprites");
            LoopListView2 list = rootGUI.LoopListView2RankingList;
            list.InitListView(Rankings.Length, OnGetItem);
            rootGUI.ObjEmptyState.SetActive(Rankings.Length == 0);

            SimpleListView tabs = rootGUI.SimpleListViewTabs;
            tabs.SetRenderer<LocalizedTabRenderer>();
            tabs.DataSource = TabKeys;
        }

        protected override void OnShow()
        {
            AddEventListeners();
            rootGUI.UITabControlTabs.RefreshTabs(false);
            rootGUI.UITabControlTabs.SelectTab(ClanTabIndex, isCall: false);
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
            rootGUI.BtnBack.SetClick(Hide);
            rootGUI.BtnInfo.SetClick(OnClickUnavailable);
            rootGUI.UITabControlTabs.AddSelectListener(OnTabSelected);
        }

        private void RemoveEventListeners()
        {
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
            LoopListView2 list = rootGUI.LoopListView2RankingList;
            list.ResetListView();
            list.MovePanelToItemIndex(0, 0f);
        }

private LoopListViewItem2 OnGetItem(LoopListView2 list, int index)
        {
            LoopListViewItem2 item = list.NewListViewItem(RankingItemName);
            RectTransform itemRect = item.CachedRectTransform;
            var row = (RectTransform)itemRect.GetChild(0);
            var ranking = Rankings[index];

            row.FindComponent<TMP_Text>("Rank").text = (FirstRank + index).ToString();
            row.FindComponent<TMP_Text>("MemberName").text = ranking.Name;
            row.FindComponent<TMP_Text>("StatusBarRectangle02Trophy/Label").text = ranking.Trophies;
            row.FindComponent<Image>("ClanIcon").sprite = _listSprites.FindComponent<Image>(ranking.Icon).sprite;

            TMP_Text clanLabel = row.FindComponent<TMP_Text>("ClanName");
            clanLabel.text = ranking.Clan;
            clanLabel.color = ranking.Clan == NoClan
                ? new Color32(161, 148, 192, 255)
                : new Color32(178, 195, 210, 255);
            foreach (Transform profile in row.Find("ProfileFrame"))
            {
                bool isVisible = profile.name == ranking.Profile
                    || (profile.name == EmptyProfile && ranking.Profile == GreenProfile);
                profile.gameObject.SetActive(isVisible);
            }

            float top = index == 0 ? ListTopInset : 0f;
            float bottom = index == Rankings.Length - 1 ? ListBottomInset : 0f;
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
