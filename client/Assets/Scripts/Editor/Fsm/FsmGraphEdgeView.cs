using Game.Core;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Editor
{
    internal sealed class FsmGraphEdgeView : Edge
    {
        private readonly Label _label;

        public FsmGraphEdgeView()
        {
            _label = new Label();
            _label.pickingMode = PickingMode.Ignore;
            _label.style.position = Position.Absolute;
            _label.style.fontSize = 11;
            _label.style.unityTextAlign = TextAnchor.MiddleCenter;
            _label.style.color = new StyleColor(new Color(0.92f, 0.92f, 0.94f));
            _label.style.backgroundColor = new StyleColor(new Color(0.12f, 0.12f, 0.14f, 0.88f));
            _label.style.paddingLeft = 6;
            _label.style.paddingRight = 6;
            _label.style.paddingTop = 1;
            _label.style.paddingBottom = 1;
            _label.style.borderTopLeftRadius = 3;
            _label.style.borderTopRightRadius = 3;
            _label.style.borderBottomLeftRadius = 3;
            _label.style.borderBottomRightRadius = 3;
            Add(_label);
            schedule.Execute(UpdateLabelPosition).Every(33);
        }

        public void SetCondition(FsmGraphEdgeData edge)
        {
            string text = FsmGraphCodeGenerator.GetEdgeLabel(edge);
            _label.text = text;
            tooltip = text;
        }

        private void UpdateLabelPosition()
        {
            if (edgeControl == null)
                return;

            float width = _label.resolvedStyle.width;
            if (float.IsNaN(width) || width <= 0f)
                width = 48f;

            Vector2 mid = (edgeControl.from + edgeControl.to) * 0.5f;
            _label.style.left = mid.x - width * 0.5f;
            _label.style.top = mid.y - 10f;
        }
    }
}
