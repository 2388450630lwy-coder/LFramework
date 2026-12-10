using Game.Core;
using Game.Core.UI.Module;
using SuperScrollView;
using TMPro;
using UnityEngine;

namespace Game.GamePlay.UI
{
    public class ClanUIModule : BaseUIModule<ClanGUI>
    {
        private const string MemberItemName = "MemberItem";
        private const float ListTopInset = 2f;
        private const float ListBottomInset = 180f;
        private const string NoClan = "No Clan";
        private const string DefaultProfile = "ProfileFrame01Nomal";
        private const string EmptyProfile = "ProfileFrame01Empty";
        private const string GreenProfile = "ProfileFrame01BorderDecoGreen";

        private static readonly (string Name, string Clan, string Trophies, string Profile)[] Members =
        {
            ("BigBoom", "Fantasy Hero", "5402", DefaultProfile),
            ("DragonCake", "Player No.1", "5398", "ProfileFrame01BorderDecoGold"),
            ("Sleepless", NoClan, "5311", EmptyProfile),
            ("youngblood", NoClan, "5276", DefaultProfile),
            ("king", NoClan, "5209", "ProfileFrame01BorderDecoHalloween"),
            ("astro", "muffinmouth", "5180", GreenProfile),
            ("shalby", NoClan, "5037", "ProfileFrame01BorderDecoRed"),
        };

        public ClanUIModule(string prefabAddress) : base(prefabAddress)
        {
        }

        protected override void OnInit()
        {
            LoopListView2 list = _rootGUI.LoopListView2MemberList;
            list.InitListView(Members.Length, OnGetItem);
        }

        protected override void OnShow()
        {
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
            _rootGUI.BtnAction2.SetClick(OnClickUnavailable);
            _rootGUI.BtnBack.SetClick(Hide);
            _rootGUI.BtnInfo.SetClick(OnClickUnavailable);
            _rootGUI.BtnLeave.SetClick(OnClickUnavailable);
            _rootGUI.BtnSearch.SetClick(OnClickUnavailable);
        }

        protected override void RemoveShowEventListener()
        {
            _rootGUI.BtnAction2.RemoveClick(OnClickUnavailable);
            _rootGUI.BtnBack.RemoveClick(Hide);
            _rootGUI.BtnInfo.RemoveClick(OnClickUnavailable);
            _rootGUI.BtnLeave.RemoveClick(OnClickUnavailable);
            _rootGUI.BtnSearch.RemoveClick(OnClickUnavailable);
        }

        private void ResetScrollViews()
        {
            LoopListView2 list = _rootGUI.LoopListView2MemberList;
            list.ResetListView();
            list.MovePanelToItemIndex(0, 0f);
        }

private LoopListViewItem2 OnGetItem(LoopListView2 list, int index)
        {
            LoopListViewItem2 item = list.NewListViewItem(MemberItemName);
            RectTransform itemRect = item.CachedRectTransform;
            var row = (RectTransform)itemRect.GetChild(0);

            var member = Members[index];
            row.FindComponent<TMP_Text>("MemberName").text = member.Name;
            row.FindComponent<TMP_Text>("StatusBarRectangle02Trophy/Label").text = member.Trophies;

            bool isHighlighted = index == 0;
            TMP_Text clanLabel = row.FindComponent<TMP_Text>("ClanName");
            clanLabel.text = member.Clan;
            clanLabel.color = isHighlighted ? new Color32(31, 252, 255, 255)
                : member.Clan == NoClan ? new Color32(161, 148, 192, 255) : new Color32(178, 195, 210, 255);

            row.Find("HighlightedBg").gameObject.SetActive(isHighlighted);
            row.Find("NormalBg").gameObject.SetActive(!isHighlighted);
            foreach (Transform profile in row.Find("ProfileFrame"))
            {
                bool isVisible = profile.name == member.Profile
                    || (profile.name == EmptyProfile && member.Profile == GreenProfile)
                    || (profile.name == "AlertDotGreen" && isHighlighted);
                profile.gameObject.SetActive(isVisible);
            }

            float top = index == 0 ? ListTopInset : 0f;
            float bottom = index == Members.Length - 1 ? ListBottomInset : 0f;
            row.anchoredPosition = new Vector2(0f, -top);
            itemRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, row.rect.height + top + bottom);
            return item;
        }

        private void OnClickUnavailable()
        {
            ToastHelper.InfoKey(LocalizationKey.UiCommonFeatureUnavailable);
        }
    }
}
