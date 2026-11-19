using Game.Core;
using Game.Core.UI.SimpleListView;

namespace Game.GamePlay.UI
{
    internal sealed class LocalizedTabRenderer : SimpleListView.BaseItemRenderer
    {
        private LocalizeText _selectedLabel;
        private LocalizeText _normalLabel;

        protected override void OnInit()
        {
            _selectedLabel = Transform.FindComponent<LocalizeText>("Selected/Label");
            _normalLabel = Transform.FindComponent<LocalizeText>("Normal/Label");
        }

        public override void Render(object data, int index)
        {
            string key = (string)data;
            _selectedLabel.SetKey(key);
            _normalLabel.SetKey(key);
        }
    }
}
