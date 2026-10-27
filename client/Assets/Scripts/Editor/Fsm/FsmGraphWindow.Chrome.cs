using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Editor.Common;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Editor
{
    public sealed partial class FsmGraphWindow
    {
        private const float DefaultSidePaneWidth = 280f;
        private const float MinSidePaneWidth = 220f;
        private const float MaxSidePaneWidth = 400f;
        private const float SplitterHitWidth = 6f;
        private const float SplitterLineWidth = 1f;
        private const float SideListHeight = 140f;
        private const float AssetFieldWidth = 200f;
        private const string OwnerClassControlName = "FsmOwnerClass";
        private const string ClassNameControlName = "FsmClassName";

        private static readonly string[] OwnerFieldKindLabels = { "bool", "int", "float", "string" };

        private VisualElement _playBarHost;
        private VisualElement _sideHost;
        private VisualElement _emptyHintHost;

        private int _sideTab = SideTabSelected;
        private string _ownerTypeButtonText = "选择已有类型";
        private string _ownerFieldNameDraft = string.Empty;
        private int _ownerFieldKindIndex;
        private int _selectedOwnerFieldIndex = -1;
        private Vector2 _ownerFieldScroll;
        private Vector2 _edgeListScroll;
        private Vector2 _sideScroll;
        private Vector2 _validationScroll;
        private string _validationText = "通过";
        private bool _isGeneratedOutdated;
        private EditorSession _session;
        private IEditorCommand _saveCommand;
        private IEditorCommand _reloadCommand;
        private IEditorCommand _addLeafCommand;
        private IEditorCommand _addCompositeCommand;
        private IEditorCommand _navigateUpCommand;
        private IEditorCommand _validateCommand;
        private IEditorCommand _generateCommand;

        [SerializeField]
        private float _sidePaneWidth = DefaultSidePaneWidth;

        private void InitializeEditorChrome()
        {
            _session = new EditorSession(() => _asset != null && EditorUtility.IsDirty(_asset));
            _saveCommand = new EditorCommand("保存", SaveAsset, () => _asset != null);
            _reloadCommand = new EditorCommand("刷新", ReloadGraph, () => _asset != null);
            _addLeafCommand = new EditorCommand("叶子", () => AddNode(false), () => _asset != null);
            _addCompositeCommand = new EditorCommand("组合", () => AddNode(true), () => _asset != null);
            _navigateUpCommand = new EditorCommand("上层", NavigateUp, () => _breadcrumb.Count > 0);
            _validateCommand = new EditorCommand("校验", () =>
                {
                    ValidateAsset();
                    UpdateStatusBar("已校验");
                },
                () => _asset != null);
            _generateCommand = new EditorCommand("生成代码", GenerateCode, () => _asset != null);
        }

        private void BuildUi()
        {
            VisualElement root = rootVisualElement;
            root.style.flexDirection = FlexDirection.Column;

            root.Add(CreateImguiBar(DrawMainToolbar));

            _playBarHost = CreateImguiBar(DrawPlayBar);
            root.Add(_playBarHost);
            RefreshPlayBarVisibility();

            var body = new VisualElement();
            body.style.flexDirection = FlexDirection.Row;
            body.style.flexGrow = 1;
            root.Add(body);

            body.Add(CreateGraphHost());
            body.Add(CreateSideSplitter());

            _sideHost = CreateImguiBar(DrawSidePanel, fillHeight: true);
            _sideHost.style.width = _sidePaneWidth;
            _sideHost.style.flexShrink = 0;
            _sideHost.style.flexGrow = 0;
            body.Add(_sideHost);

            root.Add(CreateImguiBar(DrawStatusBar));
            RefreshEmptyHint();
            root.schedule.Execute(RefreshSelectedNodeFields).Every(250);
        }

        private VisualElement CreateGraphHost()
        {
            var graphHost = new VisualElement();
            graphHost.style.flexGrow = 1;
            graphHost.style.position = Position.Relative;

            _graphView = new FsmGraphView();
            _graphView.OnRequestEnterComposite += EnterComposite;
            _graphView.GraphChanged += OnGraphChanged;
            _graphView.GraphElementsRemoved += OnGraphElementsRemoved;
            _graphView.RequestAddLeaf += () => AddNode(false);
            _graphView.RequestAddComposite += () => AddNode(true);
            _graphView.RegisterCallback<MouseUpEvent>(_ =>
            {
                RefreshSelectedNodeFields();
                RefreshSelectedEdgeFromGraph();
            });
            graphHost.Add(_graphView);

            _layerHint = new Label();
            _layerHint.pickingMode = PickingMode.Ignore;
            _layerHint.style.position = Position.Absolute;
            _layerHint.style.left = 10;
            _layerHint.style.top = 10;
            _layerHint.style.paddingLeft = 8;
            _layerHint.style.paddingRight = 8;
            _layerHint.style.paddingTop = 4;
            _layerHint.style.paddingBottom = 4;
            _layerHint.style.fontSize = 12;
            graphHost.Add(_layerHint);

            _emptyHintHost = CreateImguiBar(DrawEmptyHint, fillHeight: true);
            _emptyHintHost.style.position = Position.Absolute;
            _emptyHintHost.style.left = 0;
            _emptyHintHost.style.right = 0;
            _emptyHintHost.style.top = 0;
            _emptyHintHost.style.bottom = 0;
            graphHost.Add(_emptyHintHost);

            return graphHost;
        }

        private VisualElement CreateSideSplitter()
        {
            var splitter = new IMGUIContainer(DrawSideSplitterGui);
            splitter.style.width = SplitterHitWidth;
            splitter.style.flexShrink = 0;
            splitter.style.flexGrow = 0;
            return splitter;
        }

        private static IMGUIContainer CreateImguiBar(Action onGui, bool fillHeight = false)
        {
            var container = new IMGUIContainer(onGui);
            container.style.flexShrink = 0;
            if (!fillHeight)
                container.style.height = 21;

            return container;
        }

        private void DrawMainToolbar()
        {
            EditorToolbar.Draw(DrawMainToolbarLeft, DrawMainToolbarRight);
        }

        private void DrawMainToolbarLeft()
        {
            DrawAssetField();
            EditorToolbar.Space();
            EditorToolbar.Command(_saveCommand);
            EditorToolbar.Command(_reloadCommand);

            EditorToolbar.Space();
            EditorToolbar.Command(_addLeafCommand);
            EditorToolbar.Command(_addCompositeCommand);
            if (EditorToolbar.Button("设为默认", 70f))
                SetSelectedAsDefaultChild();
            EditorToolbar.Command(_navigateUpCommand);
        }

        private void DrawMainToolbarRight()
        {
            EditorToolbar.Command(_validateCommand);
            EditorToolbar.Command(_generateCommand, 70f);
        }

        private void DrawAssetField()
        {
            EditorGUI.BeginChangeCheck();
            FsmGraphAsset next = EditorToolbar.ObjectField(_asset, AssetFieldWidth);
            if (!EditorGUI.EndChangeCheck() || next == _asset)
                return;

            _asset = next;
            _breadcrumb.Clear();
            ReloadGraph();
        }

        private void DrawOwnerClassField()
        {
            EditorGUI.BeginChangeCheck();
            GUI.SetNextControlName(OwnerClassControlName);
            string value = GetOwnerClassDisplay();
            string next = EditorGUILayout.DelayedTextField("Owner 类", value);
            _isEditingOwnerClass = GUI.GetNameOfFocusedControl() == OwnerClassControlName;
            if (!EditorGUI.EndChangeCheck() || _asset == null)
                return;

            _asset.OwnerClassName = next ?? string.Empty;
            _asset.OwnerTypeName = string.Empty;
            RefreshOwnerTypeButton();
            SyncAllProvisionalBindings();
            MarkDirty();
            ValidateAsset();
        }

        private string GetOwnerClassDisplay()
        {
            if (_asset == null)
                return string.Empty;

            if (_isEditingOwnerClass)
                return _asset.OwnerClassName ?? string.Empty;

            if (string.IsNullOrWhiteSpace(_asset.OwnerClassName) && string.IsNullOrEmpty(_asset.OwnerTypeName))
                return string.Empty;

            return FsmGraphCodeGenerator.ResolveOwnerClassName(_asset);
        }

        private void DrawOwnerTypeButton()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PrefixLabel("已有类型");
                using (new EditorGUI.DisabledScope(_asset == null))
                {
                    if (!GUILayout.Button(_ownerTypeButtonText))
                        return;
                }
            }

            ShowOwnerTypeMenu();
        }

        private void DrawPlayBar()
        {
            if (!Application.isPlaying)
                return;

            EditorToolbar.Draw(() =>
                {
                    EditorToolbar.Label("运行高亮", 56f);
                    string[] choices = _playFsmChoices.ToArray();
                    int index = Mathf.Max(0, _playFsmChoices.IndexOf(_selectedPlayFsmKey));
                    float popupWidth = Mathf.Clamp(
                        EditorToolbar.FitWidth(_selectedPlayFsmKey, EditorStyles.toolbarPopup, 140f, 280f, 28f),
                        140f, 280f);
                    int next = EditorGUILayout.Popup(index, choices, EditorStyles.toolbarPopup,
                        GUILayout.Width(popupWidth),
                        GUILayout.Height(EditorToolbar.ControlHeight));
                    if (next != index && next >= 0 && next < _playFsmChoices.Count)
                    {
                        _selectedPlayFsmKey = _playFsmChoices[next];
                        ApplyPlayHighlight();
                    }

                    if (EditorToolbar.Button("刷新", 50f))
                        RefreshPlaySnapshots();
                },
                () => EditorToolbar.Label("只读高亮当前状态路径", 140f));
        }

        private void DrawSideSplitterGui()
        {
            Rect splitterRect = GUILayoutUtility.GetRect(SplitterHitWidth, 1f, GUILayout.Width(SplitterHitWidth),
                GUILayout.ExpandHeight(true));

            if (Event.current.type == EventType.Repaint)
            {
                Rect lineRect = new Rect(splitterRect.x + (splitterRect.width - SplitterLineWidth) * 0.5f, splitterRect.y,
                    SplitterLineWidth, splitterRect.height);
                EditorGUI.DrawRect(lineRect, GetSplitterColor());
            }

            EditorGUIUtility.AddCursorRect(splitterRect, MouseCursor.ResizeHorizontal);
            HandleSideSplitterDrag(splitterRect);
        }

        private void HandleSideSplitterDrag(Rect splitterRect)
        {
            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            Event current = Event.current;
            EventType eventType = current.GetTypeForControl(controlId);

            if (eventType == EventType.MouseDown &&
                splitterRect.Contains(current.mousePosition) &&
                current.button == 0)
            {
                GUIUtility.hotControl = controlId;
                current.Use();
                return;
            }

            if (GUIUtility.hotControl != controlId)
                return;

            if (eventType == EventType.MouseDrag)
            {
                _sidePaneWidth = Mathf.Clamp(_sidePaneWidth - current.delta.x, MinSidePaneWidth, MaxSidePaneWidth);
                if (_sideHost != null)
                    _sideHost.style.width = _sidePaneWidth;
                current.Use();
                return;
            }

            if (eventType == EventType.MouseUp)
            {
                GUIUtility.hotControl = 0;
                current.Use();
            }
        }

        private static Color GetSplitterColor()
        {
            if (EditorGUIUtility.isProSkin)
                return new Color(0.48f, 0.48f, 0.48f, 1f);

            return new Color(0.4f, 0.4f, 0.4f, 1f);
        }

        private void DrawSidePanel()
        {
            DrawSideTabs();
            using (EditorPane.BeginContent())
            {
                _sideScroll = EditorGUILayout.BeginScrollView(_sideScroll, GUILayout.ExpandHeight(true));
                DrawCurrentSidePage();
                EditorGUILayout.EndScrollView();
            }
        }

        private void DrawSideTabs()
        {
            EditorToolbar.Draw(() =>
                {
                    if (EditorToolbar.Toggle(_sideTab == SideTabGraphSettings, "图设置", 64f))
                        SetSideTab(SideTabGraphSettings);
                    if (EditorToolbar.Toggle(_sideTab == SideTabSelected, "选中", 50f))
                        SetSideTab(SideTabSelected);
                    if (EditorToolbar.Toggle(_sideTab == SideTabTransitions, "转换", 50f))
                        SetSideTab(SideTabTransitions);
                });
        }

        private void DrawCurrentSidePage()
        {
            if (_sideTab == SideTabGraphSettings)
            {
                DrawGraphSettingsPage();
                return;
            }

            if (_sideTab == SideTabTransitions)
            {
                DrawTransitionsPage();
                return;
            }

            DrawSelectedPage();
        }

        private void DrawGraphSettingsPage()
        {
            EditorGUILayout.LabelField("图与生成", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(_asset == null))
            {
                DrawOwnerClassField();
                DrawOwnerTypeButton();
                DrawNamespaceField();
            }

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Owner 字段", EditorStyles.boldLabel);
            DrawOwnerFieldList();
            DrawOwnerFieldEditor();
        }

        private void DrawNamespaceField()
        {
            string value = _asset == null
                ? string.Empty
                : FsmGraphCodeGenerator.ResolveNamespace(_asset);

            EditorGUI.BeginChangeCheck();
            string next = EditorGUILayout.DelayedTextField("命名空间", value);
            if (!EditorGUI.EndChangeCheck() || _asset == null)
                return;

            _asset.GeneratedNamespace = next ?? string.Empty;
            SyncAllProvisionalBindings();
            MarkDirty();
            ValidateAsset();
        }

        private void DrawOwnerFieldList()
        {
            _ownerFieldScroll = EditorGUILayout.BeginScrollView(_ownerFieldScroll, GUILayout.Height(SideListHeight));
            IList<FsmGraphOwnerFieldData> fields = _asset?.OwnerFields;
            if (fields == null || fields.Count == 0)
            {
                EditorGUILayout.LabelField("暂无 Owner 字段", EditorStyles.miniLabel);
            }
            else
            {
                for (int i = 0; i < fields.Count; i++)
                    DrawOwnerFieldRow(i, fields[i]);
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawOwnerFieldRow(int index, FsmGraphOwnerFieldData field)
        {
            if (field == null)
                return;

            string label = $"{FsmGraphCodeTemplates.GetOwnerFieldKindLabel(field.Kind)}  {field.Name}";
            GUIStyle style = index == _selectedOwnerFieldIndex ? EditorStyles.helpBox : EditorStyles.label;
            if (GUILayout.Button(label, style))
                _selectedOwnerFieldIndex = index;
        }

        private void DrawOwnerFieldEditor()
        {
            _ownerFieldKindIndex = EditorGUILayout.Popup("类型", _ownerFieldKindIndex, OwnerFieldKindLabels);
            _ownerFieldNameDraft = EditorGUILayout.DelayedTextField("字段名", _ownerFieldNameDraft);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("添加字段"))
                    AddOwnerField();
                if (GUILayout.Button("删除选中"))
                    RemoveSelectedOwnerField();
            }
        }

        private void DrawSelectedPage()
        {
            EditorGUILayout.LabelField("选中状态", EditorStyles.boldLabel);
            DrawClassNameField();
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("校验", EditorStyles.boldLabel);
            _validationScroll = EditorGUILayout.BeginScrollView(_validationScroll, GUILayout.MinHeight(80f));
            MessageType type = _validationErrors.Count > 0
                ? MessageType.Error
                : (_isGeneratedOutdated ? MessageType.Warning : MessageType.Info);
            EditorGUILayout.HelpBox(string.IsNullOrEmpty(_validationText) ? "通过" : _validationText, type);
            EditorGUILayout.EndScrollView();
        }

        private void DrawClassNameField()
        {
            FsmGraphNodeView selected = _graphView?.selection.OfType<FsmGraphNodeView>().FirstOrDefault();
            FsmGraphNodeData data = null;
            bool hasNode = selected != null &&
                _asset != null &&
                _asset.TryGetNode(selected.NodeId, out data);

            using (new EditorGUI.DisabledScope(!hasNode))
            {
                EditorGUI.BeginChangeCheck();
                GUI.SetNextControlName(ClassNameControlName);
                string value = GetClassNameDisplay(data);
                string next = EditorGUILayout.DelayedTextField("类名", value);
                _isEditingClassName = GUI.GetNameOfFocusedControl() == ClassNameControlName;
                if (!EditorGUI.EndChangeCheck() || !hasNode)
                    return;

                data.ClassName = next ?? string.Empty;
                FsmGraphCodeGenerator.SyncProvisionalBinding(_asset, data);
                selected.SetClassName(data.ClassName);
                MarkDirty();
            }
        }

        private string GetClassNameDisplay(FsmGraphNodeData data)
        {
            if (data == null)
                return string.Empty;

            if (_isEditingClassName)
                return data.ClassName ?? string.Empty;

            if (!string.IsNullOrEmpty(data.ClassName))
                return data.ClassName;

            return FsmGraphCodeGenerator.ResolveClassName(data);
        }

        private void DrawTransitionsPage()
        {
            EditorGUILayout.LabelField("本层转换", EditorStyles.boldLabel);
            DrawEdgeList();
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("选中转换", EditorStyles.boldLabel);
            DrawConditionInspector();
        }

        private void DrawEdgeList()
        {
            _edgeListScroll = EditorGUILayout.BeginScrollView(_edgeListScroll, GUILayout.Height(SideListHeight));
            if (_layerEdges.Count == 0)
            {
                EditorGUILayout.LabelField("本层暂无转换", EditorStyles.miniLabel);
            }
            else
            {
                for (int i = 0; i < _layerEdges.Count; i++)
                    DrawEdgeRow(i, _layerEdges[i]);
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawEdgeRow(int index, FsmGraphEdgeData edge)
        {
            if (edge == null)
                return;

            string label = $"{GetNodeDisplayName(edge.FromNodeId)} → {GetNodeDisplayName(edge.ToNodeId)}";
            GUIStyle style = index == _selectedEdgeIndex ? EditorStyles.helpBox : EditorStyles.label;
            if (!GUILayout.Button(label, style))
                return;

            if (_selectedEdgeIndex == index)
            {
                RefreshConditionKeyEditor();
                return;
            }

            _isSyncingEdgeSelection = true;
            _selectedEdgeIndex = index;
            _isSyncingEdgeSelection = false;
            BindSelectedEdgeInspector();
        }

        private void DrawConditionInspector()
        {
            FsmGraphEdgeData edge = GetSelectedEdge();
            if (edge == null)
            {
                EditorGUILayout.HelpBox("在画布连线，或从上方列表选中一条转换。", MessageType.Info);
                return;
            }

            DrawConditionSource(edge);
            if (edge.ConditionKind == FsmGraphConditionKind.None)
                return;

            bool isOwner = edge.ConditionKind == FsmGraphConditionKind.OwnerBool;
            List<string> ownerFields = FsmGraphCodeGenerator.GetOwnerFieldNames(_asset);
            if (isOwner && ownerFields.Count == 0)
            {
                EditorGUILayout.HelpBox("请先在「图设置」添加 Owner 字段。", MessageType.Warning);
                return;
            }

            if (isOwner)
                DrawOwnerConditionKey(edge, ownerFields);
            else
                DrawBlackboardConditionKey(edge);

            DrawConditionValueAndOp(edge, isOwner);
        }

        private void DrawConditionSource(FsmGraphEdgeData edge)
        {
            string[] sources =
            {
                FsmGraphCondition.GetSourceLabel(FsmGraphConditionKind.None),
                FsmGraphCondition.GetSourceLabel(FsmGraphConditionKind.BlackboardBool),
                FsmGraphCondition.GetSourceLabel(FsmGraphConditionKind.OwnerBool)
            };
            int current = IndexOfLabel(sources, FsmGraphCondition.GetSourceLabel(edge.ConditionKind));
            int next = EditorGUILayout.Popup("条件来源", current, sources);
            if (next == current)
                return;

            edge.ConditionKind = FsmGraphCondition.ParseSourceLabel(sources[next]);
            if (edge.ConditionKind == FsmGraphConditionKind.None)
            {
                edge.ConditionKey = string.Empty;
                edge.ConditionCompareValue = string.Empty;
                edge.ConditionOp = FsmGraphConditionOp.IsTrue;
                edge.ConditionValueKind = FsmGraphOwnerFieldKind.Bool;
            }
            else
            {
                ApplyConditionSourceDefaults(edge);
            }

            MarkDirty();
            RefreshConditionKeyEditor();
        }

        private void DrawOwnerConditionKey(FsmGraphEdgeData edge, List<string> ownerFields)
        {
            string currentKey = edge.ConditionKey;
            if (string.IsNullOrEmpty(currentKey) || !ownerFields.Contains(currentKey))
            {
                currentKey = ownerFields[0];
                edge.ConditionKey = currentKey;
                ApplyOwnerFieldType(edge, _asset.FindOwnerField(currentKey));
            }

            int index = Mathf.Max(0, ownerFields.IndexOf(currentKey));
            int next = EditorGUILayout.Popup("Owner 字段", index, ownerFields.ToArray());
            if (next == index)
                return;

            edge.ConditionKey = ownerFields[next];
            ApplyOwnerFieldType(edge, _asset.FindOwnerField(edge.ConditionKey));
            MarkDirty();
            RefreshConditionKeyEditor();
        }

        private void DrawBlackboardConditionKey(FsmGraphEdgeData edge)
        {
            EditorGUI.BeginChangeCheck();
            string next = EditorGUILayout.DelayedTextField("Key", edge.ConditionKey ?? string.Empty);
            if (!EditorGUI.EndChangeCheck())
                return;

            edge.ConditionKey = next ?? string.Empty;
            MarkDirty();
        }

        private void DrawConditionValueAndOp(FsmGraphEdgeData edge, bool isOwner)
        {
            using (new EditorGUI.DisabledScope(isOwner))
            {
                int kindIndex = IndexOfLabel(OwnerFieldKindLabels,
                    FsmGraphCodeTemplates.GetOwnerFieldKindLabel(edge.ConditionValueKind));
                int nextKind = EditorGUILayout.Popup("值类型", kindIndex, OwnerFieldKindLabels);
                if (nextKind != kindIndex)
                {
                    edge.ConditionValueKind = FsmGraphCodeTemplates.ParseOwnerFieldKind(OwnerFieldKindLabels[nextKind]);
                    FsmGraphCondition.EnsureCompatibleOp(edge);
                    MarkDirty();
                    RefreshConditionKeyEditor();
                }
            }

            string[] opLabels = GetAllowedOpLabels(edge.ConditionValueKind).ToArray();
            int opIndex = IndexOfLabel(opLabels, FsmGraphCondition.GetOpLabel(edge.ConditionOp));
            int nextOp = EditorGUILayout.Popup("比较", Mathf.Max(0, opIndex), opLabels);
            if (nextOp != opIndex && nextOp >= 0 && nextOp < opLabels.Length)
            {
                edge.ConditionOp = FsmGraphCondition.ParseOpLabel(opLabels[nextOp]);
                MarkDirty();
                RefreshConditionKeyEditor();
            }

            if (!FsmGraphCondition.NeedsCompareValue(edge.ConditionOp))
                return;

            EditorGUI.BeginChangeCheck();
            string compare = EditorGUILayout.DelayedTextField("比较值", edge.ConditionCompareValue ?? string.Empty);
            if (!EditorGUI.EndChangeCheck())
                return;

            edge.ConditionCompareValue = compare ?? string.Empty;
            MarkDirty();
        }

        private void DrawEmptyHint()
        {
            if (_asset != null)
                return;

            GUILayout.FlexibleSpace();
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                using (new EditorGUILayout.VerticalScope(GUILayout.MaxWidth(420f)))
                {
                    EditorGUILayout.HelpBox("请选择或创建状态图资源。\nCreate → 游戏框架 → 状态机 → 状态图", MessageType.Info);
                }

                GUILayout.FlexibleSpace();
            }

            GUILayout.FlexibleSpace();
        }

        private void DrawStatusBar()
        {
            EditorStatusBar.Draw(_session);
        }

        private void SetSideTab(int tab)
        {
            _sideTab = tab;
        }

        private static int IndexOfLabel(string[] labels, string value)
        {
            for (int i = 0; i < labels.Length; i++)
            {
                if (labels[i] == value)
                    return i;
            }

            return 0;
        }
    }
}
