using System;
using Game.Core;
using Game.Core.UI.Module;
using Game.Core.UI.SimpleListView;
using Game.GamePlay.Model;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.GamePlay.UI
{
    public class PlayerProfileUIModule : BaseUIModule<PlayerProfileGUI>
    {
        private static readonly (string Value, string Icon, Color32 Color)[] Summary =
        {
            ("4025", "ItemIconTrophy", new Color32(255, 188, 8, 255)),
            ("156", "ItemIconHeart", new Color32(255, 160, 198, 255)),
            ("3/20", "ItemIconCard1", new Color32(204, 144, 255, 255)),
        };

        private static readonly (string Key, string Value, string Icon)[] Stats =
        {
            ("ui.profile.stage_clear", "Normal 2-1", "ItemIconMap"),
            ("ui.lobby.ranking", "96,721", "ItemIconRankingGold"),
            ("ui.profile.highest_crown", "542", "ItemIconCrown1"),
            ("ui.profile.highest_league", "Silver V", "ItemIconMedalGold1"),
            ("ui.profile.monsters_defeated", "283,051", "ItemIconSkullBoss"),
            ("ui.profile.victories", "358", "ItemIconGearSword"),
        };

        private PlayerAvatarSubUIModule _playerAvatar;

        public PlayerProfileUIModule(string moduleName) : base(moduleName)
        {
        }

        protected override void OnInit()
        {
            _playerAvatar = AddSubModule<PlayerAvatarSubUIModule>(rootGUI.TransPlayerAvatar);

            Transform sprites = rootGUI.Transform.Find("Main/ListSprites");
            SimpleListView statSummary = rootGUI.SimpleListViewStatSummary;
            statSummary.SetRenderer<SummaryRenderer>();
            statSummary.DataSource = Array.ConvertAll(Summary, stat =>
                (stat.Value, stat.Color, sprites.FindComponent<Image>(stat.Icon).sprite));

            SimpleListView playerStats = rootGUI.SimpleListViewPlayerStats;
            playerStats.SetRenderer<StatRenderer>();
            playerStats.DataSource = Array.ConvertAll(Stats, stat =>
                (stat.Key, stat.Value, sprites.FindComponent<Image>(stat.Icon).sprite));
        }

        protected override void OnShow()
        {
            RefreshPlayerInfo();
        }

        protected override void OnHide()
        {
        }

        protected override void OnDispose()
        {
        }

        protected override void AddShowEventListener()
        {
            rootGUI.BtnChangeName.SetClick(OnClickChangeName);
            rootGUI.BtnClose.SetClick(Hide);
            rootGUI.BtnUidCopy.SetClick(OnClickUidCopy);
            RegisterEvent<PlayerDataChangedEvent>(OnPlayerDataChanged);
        }

        protected override void RemoveShowEventListener()
        {
            rootGUI.BtnChangeName.RemoveClick(OnClickChangeName);
            rootGUI.BtnUidCopy.RemoveClick(OnClickUidCopy);
            rootGUI.BtnClose.RemoveClick(Hide);
            UnregisterEvent<PlayerDataChangedEvent>(OnPlayerDataChanged);
        }

        private void OnClickChangeName()
        {
            UIManager.Instance.OpenAbove(UIModuleName.CHANGE_NAME_MODULE);
        }

        private void OnClickUidCopy()
        {
            GUIUtility.systemCopyBuffer = PlayerModel.Instance.PlayerId.ToString();
            ToastHelper.InfoKey(LocalizationKey.UiCommonCopiedToClipboard);
        }

        private void OnPlayerDataChanged(PlayerDataChangedEvent change)
        {
            RefreshPlayerInfo();
        }

        private void RefreshPlayerInfo()
        {
            rootGUI.TxtUserName.SetText(PlayerModel.Instance.Nickname);
            rootGUI.TxtUID.SetText($"Player ID : {PlayerModel.Instance.PlayerId}");
            _playerAvatar.Show(new PlayerAvatarShowData(PlayerAvatarShowData.OpenTarget.PlayerProfileSettings,
                PlayerModel.Instance.AvatarId, PlayerModel.Instance.AvatarFrameId));
        }

        private sealed class SummaryRenderer : SimpleListView.BaseItemRenderer
        {
            private TMP_Text _value;
            private Image _icon;

            protected override void OnInit()
            {
                _value = Transform.FindComponent<TMP_Text>("Label");
                _icon = Transform.FindComponent<Image>("Icon");
            }

            public override void Render(object data, int index)
            {
                var (value, color, icon) = ((string, Color32, Sprite))data;
                _value.text = value;
                _value.color = color;
                _icon.sprite = icon;
            }
        }

        private sealed class StatRenderer : SimpleListView.BaseItemRenderer
        {
            private LocalizeText _title;
            private TMP_Text _value;
            private Image _icon;

            protected override void OnInit()
            {
                _title = Transform.FindComponent<LocalizeText>("TextTitle");
                _value = Transform.FindComponent<TMP_Text>("Label");
                _icon = Transform.FindComponent<Image>("Icon");
            }

            public override void Render(object data, int index)
            {
                var (key, value, icon) = ((string, string, Sprite))data;
                _title.SetKey(key, _title.isActiveAndEnabled);
                _value.text = value;
                _icon.sprite = icon;
            }
        }
    }
}
