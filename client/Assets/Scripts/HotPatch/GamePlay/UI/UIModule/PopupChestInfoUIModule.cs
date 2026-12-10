using System;
using Game.Core;
using Game.Core.UI.Module;
using Game.Core.UI.SimpleListView;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.GamePlay.UI
{
    public class PopupChestInfoUIModule : BaseUIModule<PopupChestInfoGUI>, IResourceBarOwner
    {
        private static readonly (string RarityKey, string Amount, string Icon, Color32 Color)[] CardRewards =
        {
            ("ui.common.rare", "x25", "ItemIconCard2Blue", new Color32(157, 236, 255, 255)),
            ("ui.common.epic", "x10", "ItemIconCard2Purple", new Color32(221, 153, 255, 255)),
            ("ui.common.legendary", "x1", "ItemIconCard2Yellow", new Color32(248, 189, 3, 255)),
        };

        protected override bool HasBackMask => true;

        public PopupChestInfoUIModule(string prefabAddress) : base(prefabAddress)
        {
        }

        public ResourceBarRequest ResourceBar { get; private set; }

        protected override void OnInit()
        {
            ResourceBar = ResourceBarRequest.ShowWallet(_rootGUI.Main ?? _rootGUI.Transform);
            Transform sprites = _rootGUI.Transform.Find("Main/ListSprites");
            SimpleListView cardRewards = _rootGUI.SimpleListViewCardRewards;
            cardRewards.SetListDataSource<CardRewardRenderer,
                (string RarityKey, string Amount, Color32 Color, Sprite Icon)>(
                Array.ConvertAll(CardRewards, reward =>
                    (reward.RarityKey, reward.Amount, reward.Color, sprites.FindComponent<Image>(reward.Icon).sprite)));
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
            _rootGUI.BtnClose.SetClick(Hide);
            _rootGUI.BtnConfirm.SetClick(Hide);
        }

        protected override void RemoveShowEventListener()
        {
            _rootGUI.BtnClose.RemoveClick(Hide);
            _rootGUI.BtnConfirm.RemoveClick(Hide);
        }

        private sealed class CardRewardRenderer
            : SimpleListView.ItemRenderer<(string RarityKey, string Amount, Color32 Color, Sprite Icon)>
        {
            private LocalizeText _rarity;
            private TMP_Text _rarityLabel;
            private TMP_Text _amount;
            private Image _icon;

            protected override void OnInit()
            {
                _rarity = Transform.FindComponent<LocalizeText>("RarityLabel");
                _rarityLabel = _rarity.GetComponent<TMP_Text>();
                _amount = Transform.FindComponent<TMP_Text>("Label");
                _icon = Transform.FindComponent<Image>("IconCard");
            }

            protected override void OnRender((string RarityKey, string Amount, Color32 Color, Sprite Icon) data, int index)
            {
                _rarity.SetKey(data.RarityKey);
                _rarityLabel.color = data.Color;
                _amount.text = data.Amount;
                _icon.sprite = data.Icon;
            }
        }
    }
}
