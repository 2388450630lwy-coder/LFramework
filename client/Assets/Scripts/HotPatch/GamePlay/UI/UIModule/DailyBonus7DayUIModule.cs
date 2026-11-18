using System;
using Game.Core;
using Game.Core.UI.Module;
using Game.Core.UI.SimpleListView;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.GamePlay.UI
{
    public class DailyBonus7DayUIModule : BaseUIModule<DailyBonus7DayGUI>
    {
        private enum RewardState
        {
            Claimed,
            Current,
            Upcoming,
        }

        private const string CoinIcon = "ItemIconCoinGold";
        private const string GemIcon = "ItemIconGemDiamondBlue";
        private const string EnergyIcon = "ItemIconEnergyPurple";

        private static readonly (string DayKey, string Amount, RewardState State, string Icon)[] DailyRewards =
        {
            ("ui.daily_login.day_1", "500", RewardState.Claimed, CoinIcon),
            ("ui.daily_login.day_2", "100", RewardState.Claimed, GemIcon),
            ("ui.daily_login.day_3", "5", RewardState.Current, "ItemIconScroll"),
            ("ui.daily_login.day_4", "3", RewardState.Upcoming, "ItemIconKeyGold"),
            ("ui.daily_login.day_5", "10", RewardState.Upcoming, EnergyIcon),
            ("ui.daily_login.day_6", "3000", RewardState.Upcoming, CoinIcon),
        };

        private static readonly (string Amount, bool IsClaimed, string Icon)[] MilestoneRewards =
        {
            ("10", true, EnergyIcon),
            ("1", false, "ItemIconPotionGreen"),
            ("100", false, GemIcon),
            ("100", false, GemIcon),
            ("100", false, GemIcon),
        };

        public DailyBonus7DayUIModule(string moduleName) : base(moduleName)
        {
        }

        protected override void OnInit()
        {
            Transform sprites = rootGUI.Transform.Find("Main/ListSprites");
            SimpleListView dailyRewards = rootGUI.SimpleListViewDailyRewards;
            dailyRewards.SetRenderer<DayRewardRenderer>();
            dailyRewards.DataSource = Array.ConvertAll(DailyRewards, reward =>
                (reward.DayKey, reward.Amount, reward.State, sprites.FindComponent<Image>(reward.Icon).sprite));

            SimpleListView milestones = rootGUI.SimpleListViewMilestoneRewards;
            milestones.SetRenderer<MilestoneRenderer>();
            milestones.DataSource = Array.ConvertAll(MilestoneRewards, reward =>
                (reward.Amount, reward.IsClaimed, sprites.FindComponent<Image>(reward.Icon).sprite));
        }

        protected override void OnShow()
        {
            AddEventListeners();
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
            rootGUI.BtnContinue.SetClick(Hide);
        }

        private void RemoveEventListeners()
        {
            rootGUI.BtnContinue.RemoveClick(Hide);
        }

        private sealed class DayRewardRenderer : SimpleListView.BaseItemRenderer
        {
            private LocalizeText _dayLabel;

            protected override void OnInit()
            {
                _dayLabel = Transform.FindComponent<LocalizeText>("DayLabel");
            }

            public override void Render(object data, int index)
            {
                var (dayKey, amount, state, icon) = ((string, string, RewardState, Sprite))data;
                _dayLabel.SetKey(dayKey, _dayLabel.isActiveAndEnabled);
                Transform reward = Transform.Find(state.ToString());
                Transform.Find("Claimed").gameObject.SetActive(state == RewardState.Claimed);
                Transform.Find("Current").gameObject.SetActive(state == RewardState.Current);
                Transform.Find("Upcoming").gameObject.SetActive(state == RewardState.Upcoming);
                reward.FindComponent<TMP_Text>("Text").text = amount;
                reward.FindComponent<Image>("Icon").sprite = icon;
            }
        }

        private sealed class MilestoneRenderer : SimpleListView.BaseItemRenderer
        {
            private TMP_Text _amount;
            private Image _icon;

            protected override void OnInit()
            {
                _amount = Transform.FindComponent<TMP_Text>("Label");
                _icon = Transform.FindComponent<Image>("Icon");
            }

            public override void Render(object data, int index)
            {
                var (amount, isClaimed, icon) = ((string, bool, Sprite))data;
                _amount.text = amount;
                _icon.sprite = icon;
                Transform.Find("Dimmed").gameObject.SetActive(isClaimed);
                Transform.Find("IconCheck").gameObject.SetActive(isClaimed);
            }
        }
    }
}
