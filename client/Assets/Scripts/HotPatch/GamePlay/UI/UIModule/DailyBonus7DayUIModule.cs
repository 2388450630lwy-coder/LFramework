using Game.Core;
using Game.Core.UI.Module;

namespace Game.GamePlay.UI
{
    public class DailyBonus7DayUIModule : BaseUIModule<DailyBonus7DayGUI>
    {
        public DailyBonus7DayUIModule(string moduleName) : base(moduleName)
        {
        }

        protected override void OnInit()
        {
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
    }
}
