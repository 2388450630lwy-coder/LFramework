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

        public RankingUIModule(string prefabAddress) : base(prefabAddress)
        {
        }

        protected override void OnInit()
        {
            _listSprites = _rootGUI.Transform.Find("Main/ListSprites");
            LoopListView2 list = _rootGUI.LoopListView2RankingList;
            list.InitListView(Rankings.Length, OnGetItem);
            _rootGUI.ObjEmptyState.SetActive(Rankings.Length == 0);

            SimpleListView tabs = _rootGUI.SimpleListViewTabs;
            tabs.SetListDataSource<LocalizedTabRenderer, string>(TabKeys);
        }

        protected override void OnShow()
        {
            _rootGUI.UITabControlTabs.RefreshTabs(false);
            _rootGUI.UITabControlTabs.SelectTab(ClanTabIndex, isCall: false);
            ResetScrollViews();
        }

        protected override void OnHide()
        {
        }

        protected override void OnDispose()
        {
        }

        protected override void AddShowEventListener()
        {
            _rootGUI.BtnBack.SetClick(Hide);
            _rootGUI.BtnInfo.SetClick(OnClickUnavailable);
            _rootGUI.UITabControlTabs.AddSelectListener(OnTabSelected);
        }

        protected override void RemoveShowEventListener()
        {
            _rootGUI.BtnBack.RemoveClick(Hide);
            _rootGUI.BtnInfo.RemoveClick(OnClickUnavailable);
            _rootGUI.UITabControlTabs.RemoveSelectListener(OnTabSelected);
        }

        private void OnTabSelected(UITab tab)
        {
            ResetScrollViews();
        }

        private void ResetScrollViews()
        {
            LoopListView2 list = _rootGUI.LoopListView2RankingList;
            list.ResetListView();
            list.MovePanelToItemIndex(0, 0f);
        }

        private LoopListViewItem2 OnGetItem(LoopListView2 list, int index)
        {
            LoopListViewItem2 item = list.GetOrCreateItem<RankingItemView>(RankingItemName);
            if (item?.Item is not RankingItemView view)
                return null;

            var ranking = Rankings[index];
            Sprite clanIcon = _listSprites.FindComponent<Image>(ranking.Icon).sprite;
            view.SetData(ranking, index, clanIcon);
            return item;
        }

        private void OnClickUnavailable()
        {
            ToastHelper.InfoKey(LocalizationKey.UiCommonFeatureUnavailable);
        }

        private sealed class RankingItemView : LoopListViewItem2.BaseItem
        {
            private RectTransform _row;
            private TMP_Text _rank;
            private TMP_Text _memberName;
            private TMP_Text _trophies;
            private TMP_Text _clanName;
            private Image _clanIcon;
            private Transform _profileFrames;

            protected override void OnInit()
            {
                _row = (RectTransform)RectTransform.GetChild(0);
                _rank = _row.FindComponent<TMP_Text>("Rank");
                _memberName = _row.FindComponent<TMP_Text>("MemberName");
                _trophies = _row.FindComponent<TMP_Text>("StatusBarRectangle02Trophy/Label");
                _clanName = _row.FindComponent<TMP_Text>("ClanName");
                _clanIcon = _row.FindComponent<Image>("ClanIcon");
                _profileFrames = _row.Find("ProfileFrame");
            }

            public void SetData((string Name, string Clan, string Trophies, string Profile, string Icon) ranking,
                int index, Sprite clanIcon)
            {
                _rank.text = (FirstRank + index).ToString();
                _memberName.text = ranking.Name;
                _trophies.text = ranking.Trophies;
                _clanIcon.sprite = clanIcon;
                _clanName.text = ranking.Clan;
                _clanName.color = ranking.Clan == NoClan
                    ? new Color32(161, 148, 192, 255)
                    : new Color32(178, 195, 210, 255);

                foreach (Transform profile in _profileFrames)
                {
                    bool isVisible = profile.name == ranking.Profile
                        || (profile.name == EmptyProfile && ranking.Profile == GreenProfile);
                    profile.gameObject.SetActive(isVisible);
                }

                float top = index == 0 ? ListTopInset : 0f;
                float bottom = index == Rankings.Length - 1 ? ListBottomInset : 0f;
                _row.anchoredPosition = new Vector2(0f, -top);
                RectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, _row.rect.height + top + bottom);
            }
        }
    }
}
