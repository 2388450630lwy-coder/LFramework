using Game.Core;
using Game.Core.UI.Module;
using SuperScrollView;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.GamePlay.UI
{
    public class PassUIModule : BaseUIModule<PassGUI>
    {
        private const string TierItemName = "TierItem";
        private const float ListTopInset = 175f;
        private const string CurrentTierPath = "TierProgress/Point/BaseFrameConvexDiamond01Yellow";
        private const string LockedTierPath = "TierProgress/Point/BaseFrameConvexDiamond01Gray";

        private static readonly (string Level, float Progress, string FreeAmount, string FreeIcon,
            string PremiumAmount, string PremiumIcon, Color32 PremiumColor)[] Tiers =
        {
            ("1", 1f, "100", "ItemIconGemDiamondBlue", "100", "ShopItemGem1", new Color32(107, 255, 250, 255)),
            ("2", 0.591f, "1", "ItemIconChestWood", "50", "ItemIconEnergyPurple", new Color32(220, 143, 255, 255)),
            ("3", 0f, "1", "ItemIconKeyBronze", "100", "ItemIconKeyGold", new Color32(253, 199, 12, 255)),
            ("4", 0f, "30", "ItemIconScrollFeather", "1", "ItemIconChestGold", new Color32(253, 199, 12, 255)),
        };

        private Transform _listSprites;

        public PassUIModule(string moduleName) : base(moduleName)
        {
        }

        protected override void OnInit()
        {
            _listSprites = rootGUI.Transform.Find("Main/ListSprites");
            LoopListView2 list = rootGUI.LoopListView2TierList;
            list.InitListView(Tiers.Length, OnGetItem);
        }

        protected override void OnShow()
        {
            AddEventListeners();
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
        }

        private void RemoveEventListeners()
        {
            rootGUI.BtnBack.RemoveClick(Hide);
            rootGUI.BtnInfo.RemoveClick(OnClickUnavailable);
        }

        private void ResetScrollViews()
        {
            LoopListView2 list = rootGUI.LoopListView2TierList;
            list.ResetListView();
            list.MovePanelToItemIndex(0, 0f);
        }

private LoopListViewItem2 OnGetItem(LoopListView2 list, int index)
        {
            LoopListViewItem2 item = list.NewListViewItem(TierItemName);
            RectTransform itemRect = item.CachedRectTransform;
            var row = (RectTransform)itemRect.GetChild(0);
            bool isFirstTier = index == 0;
            RenderTier(row, index, isFirstTier);

            float top = isFirstTier ? ListTopInset : 0f;
            row.anchoredPosition = new Vector2(0f, -top);
            itemRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, row.rect.height + top);
            return item;
        }

        private void RenderTier(Transform row, int index, bool isFirstTier)
        {
            var tier = Tiers[index];
            bool isUnlocked = tier.Progress > 0f;
            bool isCurrent = isUnlocked && !isFirstTier;
            row.FindComponent<Slider>("TierProgress").SetValueWithoutNotify(tier.Progress);
            Transform currentTier = row.Find(CurrentTierPath);
            Transform lockedTier = row.Find(LockedTierPath);
            Transform point = isUnlocked ? currentTier : lockedTier;
            point.FindComponent<TMP_Text>("Label").text = tier.Level;
            currentTier.gameObject.SetActive(isUnlocked);
            lockedTier.gameObject.SetActive(!isUnlocked);

            Image freeIcon = row.FindComponent<Image>("FreeReward/Icon");
            freeIcon.sprite = _listSprites.FindComponent<Image>(tier.FreeIcon).sprite;
            freeIcon.color = isFirstTier ? new Color32(255, 255, 255, 102) : Color.white;
            TMP_Text freeLabel = row.FindComponent<TMP_Text>("FreeReward/Label");
            freeLabel.text = tier.FreeAmount;
            freeLabel.color = isFirstTier ? new Color32(107, 255, 250, 102) : Color.white;
            row.FindComponent<Image>("PremiumReward/Icon").sprite =
                _listSprites.FindComponent<Image>(tier.PremiumIcon).sprite;
            TMP_Text premiumLabel = row.FindComponent<TMP_Text>("PremiumReward/Label");
            premiumLabel.text = tier.PremiumAmount;
            premiumLabel.color = tier.PremiumColor;

            row.Find("BgTopLeft").gameObject.SetActive(isFirstTier);
            row.Find("BgTopRight").gameObject.SetActive(isFirstTier);
            row.Find("FreeLabel").gameObject.SetActive(isFirstTier);
            row.Find("PremiumLabel").gameObject.SetActive(isFirstTier);
            bool isFirstLockedTier = !isUnlocked && !isFirstTier && Tiers[index - 1].Progress > 0f;
            row.Find("LockedDivider").gameObject.SetActive(isFirstLockedTier);
            row.Find("FreeReward/Check").gameObject.SetActive(isFirstTier);
            row.Find("FreeReward/Light").gameObject.SetActive(isCurrent);
            row.Find("FreeReward/Glow").gameObject.SetActive(isCurrent);
        }

        private void OnClickUnavailable()
        {
            ToastHelper.InfoKey("ui.common.feature_unavailable");
        }
    }
}
