using Game.Core;
using Game.Core.UI.Module;
using TMPro;
using UnityEngine.UI;

namespace Game.GamePlay.UI
{
    public class DungeonUIModule : SubUIModule<DungeonGUI>
    {
        private static readonly string[][] ModeNames =
        {
            new[] { "时空试炼", "時空試煉", "Time Trials", "시공의 시련" },
            new[] { "宝藏迷城", "寶藏迷城", "Treasure Maze", "보물 미궁" },
            new[] { "怪物狂潮", "怪物狂潮", "Monster Rush", "몬스터 러시" },
            new[] { "巨龙讨伐", "巨龍討伐", "Dragon Hunt", "드래곤 토벌" },
        };

        private Button[] _modeButtons;

        protected override void OnInit()
        {
            _modeButtons = new[] { _rootGUI.BtnClock, _rootGUI.BtnTreasure, _rootGUI.BtnArena, _rootGUI.BtnDragon };
        }

        protected override void OnShow()
        {
            RefreshLabels();
        }

        protected override void AddShowEventListener()
        {
            foreach (Button button in _modeButtons)
                button.SetClick(OnClickUnavailable);
            RegisterEvent<LanguageChangedEvent>(OnLanguageChanged);
        }

        protected override void RemoveShowEventListener()
        {
            foreach (Button button in _modeButtons)
                button.RemoveClick(OnClickUnavailable);
            UnregisterEvent<LanguageChangedEvent>(OnLanguageChanged);
        }

        private void OnLanguageChanged(LanguageChangedEvent change)
        {
            RefreshLabels();
        }

        private void RefreshLabels()
        {
            int language = (int)LocalizationManager.Instance.CurrentLanguage;
            for (int i = 0; i < _modeButtons.Length; i++)
                _modeButtons[i].GetComponentInChildren<TMP_Text>().text = ModeNames[i][language];
        }

        private void OnClickUnavailable()
        {
            ToastHelper.InfoKey(LocalizationKey.UiCommonFeatureUnavailable);
        }
    }
}
