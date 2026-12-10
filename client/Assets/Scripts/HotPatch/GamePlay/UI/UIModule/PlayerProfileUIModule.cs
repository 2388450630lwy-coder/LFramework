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

        protected override bool HasBackMask => true;

        public PlayerProfileUIModule(string prefabAddress) : base(prefabAddress)
        {
        }

        protected override void OnInit()
        {
            _playerAvatar = AddSubModule<PlayerAvatarSubUIModule>(_rootGUI.TransPlayerAvatar);

            Transform sprites = _rootGUI.Transform.Find("Main/ListSprites");
            SimpleListView statSummary = _rootGUI.SimpleListViewStatSummary;
            statSummary.SetListDataSource<SummaryRenderer, (string Value, Color32 Color, Sprite Icon)>(
                Array.ConvertAll(Summary, stat =>
                    (stat.Value, stat.Color, sprites.FindComponent<Image>(stat.Icon).sprite)));

            SimpleListView playerStats = _rootGUI.SimpleListViewPlayerStats;
            playerStats.SetListDataSource<StatRenderer, (string Key, string Value, Sprite Icon)>(
                Array.ConvertAll(Stats, stat =>
                    (stat.Key, stat.Value, sprites.FindComponent<Image>(stat.Icon).sprite)));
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
            _rootGUI.BtnChangeName.SetClick(OnClickChangeName);
            _rootGUI.BtnClose.SetClick(Hide);
            _rootGUI.BtnUidCopy.SetClick(OnClickUidCopy);
            RegisterEvent<PlayerDataChangedEvent>(OnPlayerDataChanged);
        }

        protected override void RemoveShowEventListener()
        {
            _rootGUI.BtnChangeName.RemoveClick(OnClickChangeName);
            _rootGUI.BtnUidCopy.RemoveClick(OnClickUidCopy);
            _rootGUI.BtnClose.RemoveClick(Hide);
            UnregisterEvent<PlayerDataChangedEvent>(OnPlayerDataChanged);
        }

        private void OnClickChangeName()
        {
            UIManager.Instance.Navigate(UIModuleName.CHANGE_NAME_MODULE);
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
            _rootGUI.TxtUserName.SetText(PlayerModel.Instance.Nickname);
            _rootGUI.TxtUID.SetText($"Player ID : {PlayerModel.Instance.PlayerId}");
            _playerAvatar.Show(new PlayerAvatarShowData(PlayerAvatarShowData.OpenTarget.PlayerProfileSettings,
                PlayerModel.Instance.AvatarId, PlayerModel.Instance.AvatarFrameId));
        }

        private sealed class SummaryRenderer : SimpleListView.ItemRenderer<(string Value, Color32 Color, Sprite Icon)>
        {
            private TMP_Text _value;
            private Image _icon;

            protected override void OnInit()
            {
                _value = Transform.FindComponent<TMP_Text>("Label");
                _icon = Transform.FindComponent<Image>("Icon");
            }

            protected override void OnRender((string Value, Color32 Color, Sprite Icon) data, int index)
            {
                _value.text = data.Value;
                _value.color = data.Color;
                _icon.sprite = data.Icon;
            }
        }

        private sealed class StatRenderer : SimpleListView.ItemRenderer<(string Key, string Value, Sprite Icon)>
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

            protected override void OnRender((string Key, string Value, Sprite Icon) data, int index)
            {
                _title.SetKey(data.Key);
                _value.text = data.Value;
                _icon.sprite = data.Icon;
            }
        }
    }
}
