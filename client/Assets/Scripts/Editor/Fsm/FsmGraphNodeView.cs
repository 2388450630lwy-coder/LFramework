using Game.Core;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Editor
{
    internal sealed class FsmGraphNodeView : Node
    {
        private const float MinNodeWidth = 200f;
        private const float MaxNodeWidth = 340f;
        private const float TitleExtraWidth = 24f;
        private const string TitleLabelName = "title-label";

        private static readonly Color LeafBg = new Color(0.22f, 0.28f, 0.34f);
        private static readonly Color CompositeBg = new Color(0.20f, 0.32f, 0.42f);
        private static readonly Color HighlightColor = new Color(1f, 0.82f, 0.25f);
        private static readonly Color RootTagColor = new Color(0.45f, 0.85f, 0.55f);
        private static readonly Color CompositeTagColor = new Color(0.55f, 0.78f, 1f);

        public string NodeId { get; }

        public Port InputPort { get; private set; }

        public Port OutputPort { get; private set; }

        public bool IsComposite { get; }

        public string StateTypeName { get; }

        private readonly Label _typeLabel;
        private readonly Label _idLabel;
        private readonly Label _defaultLabel;
        private readonly VisualElement _accent;

        public FsmGraphNodeView(FsmGraphNodeData data, bool isRootNode)
        {
            NodeId = data.Id;
            IsComposite = data.IsComposite;
            StateTypeName = data.StateTypeName;

            style.minHeight = 72f;
            HideCollapseButton();
            ConfigureTitleContainer();
            _accent = CreateAccentBar(data.IsComposite);
            Add(_accent);
            ApplyBackground(data.IsComposite);

            InputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(bool));
            InputPort.portName = "入";
            inputContainer.Add(InputPort);

            OutputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(bool));
            OutputPort.portName = "出";
            outputContainer.Add(OutputPort);

            var body = new VisualElement();
            body.style.paddingLeft = 8;
            body.style.paddingRight = 8;
            body.style.paddingBottom = 6;
            mainContainer.Add(body);

            _typeLabel = CreateCenteredLabel(string.Empty, 12, FontStyle.Bold);
            _typeLabel.style.marginTop = 2;
            _typeLabel.style.whiteSpace = WhiteSpace.Normal;
            body.Add(_typeLabel);

            _idLabel = CreateCenteredLabel($"ID  {FsmGraphTypeUtil.ShortId(data.Id)}", 10, FontStyle.Normal);
            _idLabel.style.opacity = 0.65f;
            _idLabel.style.marginBottom = 2;
            body.Add(_idLabel);

            var tagRow = new VisualElement();
            tagRow.style.flexDirection = FlexDirection.Row;
            tagRow.style.flexWrap = Wrap.Wrap;
            tagRow.style.justifyContent = Justify.Center;
            body.Add(tagRow);

            if (isRootNode)
                tagRow.Add(CreateTag("根节点", RootTagColor));

            if (data.IsComposite)
            {
                tagRow.Add(CreateTag("组合", CompositeTagColor));

                _defaultLabel = CreateCenteredLabel(BuildDefaultText(data.DefaultChildNodeId), 10, FontStyle.Normal);
                _defaultLabel.style.marginTop = 4;
                _defaultLabel.style.opacity = 0.85f;
                _defaultLabel.style.whiteSpace = WhiteSpace.Normal;
                body.Add(_defaultLabel);

                var enterHint = CreateCenteredLabel("双击进入子图", 10, FontStyle.Normal);
                enterHint.style.opacity = 0.55f;
                enterHint.style.marginTop = 2;
                body.Add(enterHint);
            }
            else
            {
                tagRow.Add(CreateTag("叶子", new Color(0.7f, 0.75f, 0.8f)));
                _defaultLabel = null;
            }

            float width = ApplyDisplayName(ResolveDisplayName(data));
            SetPosition(new Rect(data.Position.x, data.Position.y, width, 100f));
            RefreshExpandedState();
            RefreshPorts();
        }

        public void SetHighlighted(bool highlighted)
        {
            if (highlighted)
            {
                style.borderTopColor = new StyleColor(HighlightColor);
                style.borderBottomColor = new StyleColor(HighlightColor);
                style.borderLeftColor = new StyleColor(HighlightColor);
                style.borderRightColor = new StyleColor(HighlightColor);
                style.borderTopWidth = 2;
                style.borderBottomWidth = 2;
                style.borderLeftWidth = 2;
                style.borderRightWidth = 2;
                return;
            }

            style.borderTopWidth = 0;
            style.borderBottomWidth = 0;
            style.borderLeftWidth = 0;
            style.borderRightWidth = 0;
        }

        public void SetClassName(string className)
        {
            string displayName = string.IsNullOrWhiteSpace(className)
                ? FsmGraphTypeUtil.GetDisplayName(StateTypeName)
                : className.Trim();
            ApplyDisplayName(displayName);
        }

        private float ApplyDisplayName(string displayName)
        {
            string text = string.IsNullOrWhiteSpace(displayName) ? "未命名" : displayName.Trim();
            title = text;
            tooltip = text;
            if (_typeLabel != null)
                _typeLabel.text = text;

            float contentWidth = MeasureTitleWidth(text) + TitleExtraWidth;
            float width = Mathf.Clamp(contentWidth, MinNodeWidth, MaxNodeWidth);
            style.width = width;
            style.minWidth = MinNodeWidth;
            style.maxWidth = MaxNodeWidth;

            ApplyTitleLabelStyle(text, contentWidth > MaxNodeWidth);
            return width;
        }

        private void ApplyTitleLabelStyle(string text, bool shouldWrap)
        {
            Label titleLabel = this.Q<Label>(TitleLabelName);
            if (titleLabel == null)
                return;

            titleLabel.text = text;
            titleLabel.tooltip = text;
            titleLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            titleLabel.style.flexGrow = 1;
            titleLabel.style.flexShrink = 1;
            titleLabel.style.minWidth = 0;
            titleLabel.style.overflow = Overflow.Hidden;
            titleLabel.style.whiteSpace = shouldWrap ? WhiteSpace.Normal : WhiteSpace.NoWrap;
            titleLabel.style.textOverflow = shouldWrap ? TextOverflow.Clip : TextOverflow.Ellipsis;
        }

        private void HideCollapseButton()
        {
            if (titleButtonContainer == null)
                return;

            titleButtonContainer.style.display = DisplayStyle.None;
        }

        private void ConfigureTitleContainer()
        {
            titleContainer.style.justifyContent = Justify.Center;
            titleContainer.style.alignItems = Align.Center;
            titleContainer.style.paddingLeft = 8;
            titleContainer.style.paddingRight = 8;
            titleContainer.style.minHeight = 24;
        }

        private VisualElement CreateAccentBar(bool isComposite)
        {
            var accent = new VisualElement();
            accent.pickingMode = PickingMode.Ignore;
            accent.style.position = Position.Absolute;
            accent.style.left = 0;
            accent.style.right = 0;
            accent.style.top = 0;
            accent.style.height = 3;
            accent.style.backgroundColor = isComposite
                ? CompositeTagColor
                : new Color(0.55f, 0.65f, 0.75f);
            return accent;
        }

        private static string ResolveDisplayName(FsmGraphNodeData data)
        {
            if (!string.IsNullOrWhiteSpace(data.ClassName))
                return data.ClassName.Trim();

            return FsmGraphTypeUtil.GetDisplayName(data.StateTypeName);
        }

        private void ApplyBackground(bool isComposite)
        {
            Color bg = isComposite ? CompositeBg : LeafBg;
            mainContainer.style.backgroundColor = new StyleColor(bg);
            titleContainer.style.backgroundColor = new StyleColor(bg * 0.92f);
        }

        private static Label CreateCenteredLabel(string text, int fontSize, FontStyle fontStyle)
        {
            var label = new Label(text);
            label.style.fontSize = fontSize;
            label.style.unityFontStyleAndWeight = fontStyle;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.flexGrow = 1;
            label.style.whiteSpace = WhiteSpace.NoWrap;
            label.style.overflow = Overflow.Hidden;
            label.style.textOverflow = TextOverflow.Ellipsis;
            return label;
        }

        private static Label CreateTag(string text, Color color)
        {
            var tag = new Label(text);
            tag.style.fontSize = 10;
            tag.style.color = color;
            tag.style.unityTextAlign = TextAnchor.MiddleCenter;
            tag.style.backgroundColor = new StyleColor(new Color(color.r, color.g, color.b, 0.18f));
            tag.style.paddingLeft = 6;
            tag.style.paddingRight = 6;
            tag.style.paddingTop = 1;
            tag.style.paddingBottom = 1;
            tag.style.marginRight = 4;
            tag.style.marginTop = 2;
            tag.style.borderTopLeftRadius = 3;
            tag.style.borderTopRightRadius = 3;
            tag.style.borderBottomLeftRadius = 3;
            tag.style.borderBottomRightRadius = 3;
            return tag;
        }

        private static string BuildDefaultText(string defaultChildId)
        {
            if (string.IsNullOrEmpty(defaultChildId))
                return "默认子状态：未设置";

            return $"默认子状态：{FsmGraphTypeUtil.ShortId(defaultChildId)}";
        }

        private static float MeasureTitleWidth(string text)
        {
            return Mathf.Ceil(EditorStyles.boldLabel.CalcSize(new GUIContent(text ?? string.Empty)).x);
        }
    }
}
