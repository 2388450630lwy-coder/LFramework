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

        protected override bool IsShowMask => true;

        public DailyBonus7DayUIModule(string moduleName) : base(moduleName)
        {
        }

        protected override void OnInit()
        {
            Transform sprites = rootGUI.Transform.Find("Main/ListSprites");
            SimpleListView dailyRewards = rootGUI.SimpleListViewDailyRewards;
            dailyRewards.SetListDataSource<DayRewardRenderer,
                (string DayKey, string Amount, RewardState State, Sprite Icon)>(
                Array.ConvertAll(DailyRewards, reward =>
                    (reward.DayKey, reward.Amount, reward.State, sprites.FindComponent<Image>(reward.Icon).sprite)));

            SimpleListView milestones = rootGUI.SimpleListViewMilestoneRewards;
            milestones.SetListDataSource<MilestoneRenderer, (string Amount, bool IsClaimed, Sprite Icon)>(
                Array.ConvertAll(MilestoneRewards, reward =>
                    (reward.Amount, reward.IsClaimed, sprites.FindComponent<Image>(reward.Icon).sprite)));
        }

        protected override void OnShow()
        {
        }

        protected override void OnHide()
        {
        }

        protected override void OnDispose()
        {
        }

        protected override void AddShowEventListener()
        {
            rootGUI.BtnContinue.SetClick(Hide);
        }

        protected override void RemoveShowEventListener()
        {
            rootGUI.BtnContinue.RemoveClick(Hide);
        }

        private sealed class DayRewardRenderer
            : SimpleListView.ItemRenderer<(string DayKey, string Amount, RewardState State, Sprite Icon)>
        {
            private LocalizeText _dayLabel;

            protected override void OnInit()
            {
                _dayLabel = Transform.FindComponent<LocalizeText>("DayLabel");
            }

            protected override void OnRender((string DayKey, string Amount, RewardState State, Sprite Icon) data, int index)
            {
                _dayLabel.SetKey(data.DayKey);
                Transform reward = Transform.Find(data.State.ToString());
                Transform.Find("Claimed").gameObject.SetActive(data.State == RewardState.Claimed);
                Transform.Find("Current").gameObject.SetActive(data.State == RewardState.Current);
                Transform.Find("Upcoming").gameObject.SetActive(data.State == RewardState.Upcoming);
                reward.FindComponent<TMP_Text>("Text").text = data.Amount;
                reward.FindComponent<Image>("Icon").sprite = data.Icon;
            }
        }

        private sealed class MilestoneRenderer
            : SimpleListView.ItemRenderer<(string Amount, bool IsClaimed, Sprite Icon)>
        {
            private TMP_Text _amount;
            private Image _icon;

            protected override void OnInit()
            {
                _amount = Transform.FindComponent<TMP_Text>("Label");
                _icon = Transform.FindComponent<Image>("Icon");
            }

            protected override void OnRender((string Amount, bool IsClaimed, Sprite Icon) data, int index)
            {
                _amount.text = data.Amount;
                _icon.sprite = data.Icon;
                Transform.Find("Dimmed").gameObject.SetActive(data.IsClaimed);
                Transform.Find("IconCheck").gameObject.SetActive(data.IsClaimed);
            }
        }
    }
}
