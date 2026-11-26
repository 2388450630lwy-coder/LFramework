using Game.Core;
using Game.Core.UI.SimpleListView;

namespace Game.GamePlay.UI
{
    internal sealed class LocalizedTabRenderer : SimpleListView.ItemRenderer<string>
    {
        private LocalizeText _selectedLabel;
        private LocalizeText _normalLabel;

        protected override void OnInit()
        {
            _selectedLabel = Transform.FindComponent<LocalizeText>("Selected/Label");
            _normalLabel = Transform.FindComponent<LocalizeText>("Normal/Label");
        }

        protected override void OnRender(string data, int index)
        {
            _selectedLabel.SetKey(data);
            _normalLabel.SetKey(data);
        }
    }
}
