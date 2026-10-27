using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Editor.Common;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Editor
{
    public sealed partial class FsmGraphWindow : EditorWindow
    {
        private const string MenuPath = "游戏框架/状态机/状态图编辑器";
        private const int CompositeFsmStateMaxDepth = 8;
        private const string NoneChoice = "（无）";
        private const int SideTabGraphSettings = 0;
        private const int SideTabSelected = 1;
        private const int SideTabTransitions = 2;

        private FsmGraphAsset _asset;
        private FsmGraphView _graphView;
        private readonly List<string> _breadcrumb = new();
        private readonly List<string> _validationErrors = new();

        private List<FsmRuntimeSnapshot> _playSnapshots = new();
        private readonly List<string> _playFsmChoices = new() { NoneChoice };
        private string _selectedPlayFsmKey = NoneChoice;
        private List<FsmGraphEdgeData> _layerEdges = new();
        private int _selectedEdgeIndex = -1;
        private bool _isSyncingEdgeSelection;
        private Label _layerHint;
        private bool _isEditingClassName;
        private bool _isEditingOwnerClass;

        [MenuItem(MenuPath, false, 30)]
        public static void Open()
        {
            var window = GetWindow<FsmGraphWindow>();
            window.titleContent = new GUIContent("状态图编辑器");
            window.minSize = new Vector2(1024f, 640f);
        }

        public static void Open(FsmGraphAsset asset)
        {
            Open();
            var window = GetWindow<FsmGraphWindow>();
            window.SetAsset(asset);
        }

        public void SetAsset(FsmGraphAsset asset)
        {
            _asset = asset;
            _breadcrumb.Clear();
            ReloadGraph();
        }

        public override void SaveChanges()
        {
            SaveAsset();
            base.SaveChanges();
        }

        private void OnEnable()
        {
            InitializeEditorChrome();
            rootVisualElement.Clear();
            BuildUi();
            ReloadGraph();
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        }

        private void Update()
        {
            if (!Application.isPlaying || _asset == null)
                return;

            RefreshPlaySnapshots();
            ApplyPlayHighlight();
        }

        private void RefreshEmptyHint()
        {
            if (_emptyHintHost == null)
                return;

            bool isEmpty = _asset == null;
            _emptyHintHost.style.display = isEmpty ? DisplayStyle.Flex : DisplayStyle.None;
            _emptyHintHost.pickingMode = isEmpty ? PickingMode.Position : PickingMode.Ignore;
        }

        private void RefreshOwnerTypeButton()
        {
            if (_asset == null)
            {
                _ownerTypeButtonText = "选择已有类型";
                return;
            }

            string display = FsmGraphTypeUtil.GetOwnerDisplayName(_asset.OwnerTypeName);
            _ownerTypeButtonText = display == "未设置" ? "选择已有类型" : display;
        }

        private void RefreshOwnerFieldList()
        {
            if (_asset?.OwnerFields == null)
            {
                _selectedOwnerFieldIndex = -1;
                return;
            }

            if (_selectedOwnerFieldIndex >= _asset.OwnerFields.Count)
                _selectedOwnerFieldIndex = -1;
        }

        private void AddOwnerField()
        {
            if (_asset == null)
            {
                EditorUtility.DisplayDialog("状态图编辑器", "请先选择图资源。", "确定");
                return;
            }

            string name = _ownerFieldNameDraft?.Trim();
            if (string.IsNullOrEmpty(name))
            {
                EditorUtility.DisplayDialog("状态图编辑器", "请输入字段名，例如 IsDead。", "确定");
                return;
            }

            if (_asset.OwnerFields == null)
                _asset.OwnerFields = new List<FsmGraphOwnerFieldData>();

            name = FsmGraphCodeGenerator.SanitizeIdentifier(name);
            if (!FsmGraphCodeGenerator.IsValidIdentifier(name))
            {
                EditorUtility.DisplayDialog("状态图编辑器", $"字段名非法：{name}", "确定");
                return;
            }

            for (int i = 0; i < _asset.OwnerFields.Count; i++)
            {
                FsmGraphOwnerFieldData existing = _asset.OwnerFields[i];
                if (existing != null && existing.Name == name)
                {
                    EditorUtility.DisplayDialog("状态图编辑器", $"字段已存在：{name}", "确定");
                    return;
                }
            }

            string kindLabel = OwnerFieldKindLabels[Mathf.Clamp(_ownerFieldKindIndex, 0,
                OwnerFieldKindLabels.Length - 1)];
            _asset.OwnerFields.Add(new FsmGraphOwnerFieldData
            {
                Name = name,
                Kind = FsmGraphCodeTemplates.ParseOwnerFieldKind(kindLabel)
            });

            _ownerFieldNameDraft = string.Empty;
            MarkDirty();
            RefreshOwnerFieldList();
            RefreshConditionKeyEditor();
        }

        private void RemoveSelectedOwnerField()
        {
            if (_asset?.OwnerFields == null)
                return;

            int index = _selectedOwnerFieldIndex;
            if (index < 0 || index >= _asset.OwnerFields.Count)
                return;

            _asset.OwnerFields.RemoveAt(index);
            MarkDirty();
            RefreshOwnerFieldList();
            RefreshConditionKeyEditor();
        }

        private void ShowOwnerTypeMenu()
        {
            if (_asset == null)
                return;

            FsmGraphTypeUtil.InvalidateCache();
            IReadOnlyList<Type> types = FsmGraphTypeUtil.GetOwnerCandidateTypes();
            string currentAqn = _asset.OwnerTypeName;
            Type currentType = string.IsNullOrEmpty(currentAqn) ? null : Type.GetType(currentAqn);

            var menu = new GenericMenu();
            menu.AddItem(new GUIContent("（未设置）"), currentType == null && string.IsNullOrEmpty(currentAqn), () =>
            {
                ApplyOwnerType(null);
            });
            menu.AddSeparator(string.Empty);

            if (!string.IsNullOrEmpty(currentAqn) && currentType == null)
            {
                menu.AddDisabledItem(new GUIContent($"当前无法解析：{currentAqn}"));
                menu.AddSeparator(string.Empty);
            }

            bool added = false;
            for (int i = 0; i < types.Count; i++)
            {
                Type type = types[i];
                if (type == null)
                    continue;

                added = true;
                string menuPath = (type.FullName ?? type.Name).Replace('.', '/');
                bool selected = currentType == type;
                Type captured = type;
                menu.AddItem(new GUIContent(menuPath), selected, () => ApplyOwnerType(captured));
            }

            if (!added)
                menu.AddDisabledItem(new GUIContent("没有可用的 Game.* 类型"));

            menu.ShowAsContext();
        }

        private void ApplyOwnerType(Type ownerType)
        {
            if (_asset == null)
                return;

            if (ownerType == null)
            {
                _asset.OwnerTypeName = string.Empty;
                _asset.OwnerClassName = string.Empty;
                RefreshOwnerTypeButton();
                MarkDirty();
                ValidateAsset();
                UpdateStatusBar();
                return;
            }

            _asset.OwnerTypeName = FsmGraphTypeUtil.GetAssemblyQualifiedName(ownerType);
            _asset.OwnerClassName = ownerType.Name;
            RefreshOwnerTypeButton();
            SyncAllProvisionalBindings();
            MarkDirty();
            ValidateAsset();
            UpdateStatusBar();
        }

        private void SyncAllProvisionalBindings()
        {
            if (_asset?.Nodes == null)
                return;

            for (int i = 0; i < _asset.Nodes.Count; i++)
            {
                FsmGraphNodeData node = _asset.Nodes[i];
                if (node == null || string.IsNullOrWhiteSpace(node.ClassName))
                    continue;

                if (!string.IsNullOrEmpty(node.StateTypeName))
                {
                    Type existing = Type.GetType(node.StateTypeName);
                    if (existing != null)
                        continue;
                }

                FsmGraphCodeGenerator.SyncProvisionalBinding(_asset, node);
            }
        }

        private void ReloadGraph()
        {
            RefreshOwnerTypeButton();
            RefreshOwnerFieldList();
            SyncAllProvisionalBindings();
            RefreshEmptyHint();
            HashSet<string> highlights = BuildHighlightSet();
            string parentId = _breadcrumb.Count == 0 ? null : _breadcrumb[_breadcrumb.Count - 1];
            _graphView?.LoadLayer(_asset, parentId, highlights);
            RefreshEdgeList();
            RefreshConditionKeyEditor();
            UpdateLayerHint();
            ValidateAsset();
            UpdateStatusBar();
            RefreshSelectedNodeFields();
        }

        private void RefreshSelectedNodeFields()
        {
            Repaint();
        }

        private void GenerateCode()
        {
            if (_asset == null)
            {
                EditorUtility.DisplayDialog("状态图编辑器", "请先选择图资源。", "确定");
                return;
            }

            SaveAsset();
            if (!FsmGraphCodeGenerator.TryGenerate(_asset, out string message))
            {
                EditorUtility.DisplayDialog("生成代码失败", message, "确定");
                UpdateStatusBar("生成失败");
                return;
            }

            Debug.Log($"[状态图] {message}");
            UpdateStatusBar("已生成代码");
            ReloadGraph();
            EditorUtility.DisplayDialog("生成代码", message, "确定");
        }

        private void SaveAsset()
        {
            if (_asset == null)
                return;

            RecordUndo("保存状态图");
            _graphView.SyncPositionsToAsset(_asset);
            SyncEdgesFromView();
            SyncCompositeChildrenFromLayer();
            PersistAssetToDisk();
            ValidateAsset();
            UpdateStatusBar("已保存");
            Debug.Log($"[状态图] 已保存: {_asset.name}, 节点={_asset.Nodes.Count}, 边={_asset.Edges.Count}");
        }

        private void MarkDirty()
        {
            if (_asset == null)
                return;

            RecordUndo("修改状态图");
            // 重新赋值 List，确保 Unity 序列化嵌套元素变更
            _asset.Nodes = new List<FsmGraphNodeData>(_asset.Nodes);
            _asset.Edges = new List<FsmGraphEdgeData>(_asset.Edges);
            _asset.OwnerFields = new List<FsmGraphOwnerFieldData>(_asset.OwnerFields);
            EditorUtility.SetDirty(_asset);
            _graphView?.RefreshEdgeLabels(_asset);
            ValidateAsset();
            UpdateStatusBar();
        }

        private void RecordUndo(string operation)
        {
            if (_asset == null)
                return;

            Undo.RecordObject(_asset, operation);
        }

        private void PersistAssetToDisk()
        {
            if (_asset == null)
                return;

            _asset.Nodes = new List<FsmGraphNodeData>(_asset.Nodes);
            _asset.Edges = new List<FsmGraphEdgeData>(_asset.Edges);
            _asset.OwnerFields = new List<FsmGraphOwnerFieldData>(_asset.OwnerFields);
            EditorUtility.SetDirty(_asset);
#if UNITY_2021_2_OR_NEWER
            AssetDatabase.SaveAssetIfDirty(_asset);
#else
            AssetDatabase.SaveAssets();
#endif
            AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(_asset), ImportAssetOptions.ForceUpdate);
        }

        private void ValidateAsset()
        {
            if (_asset == null)
            {
                _validationErrors.Clear();
                _validationText = "未选择图资源。";
                _isGeneratedOutdated = false;
                return;
            }

            bool ok = FsmGraphValidator.Validate(_asset, _validationErrors);
            _isGeneratedOutdated = FsmGraphCodeGenerator.IsGeneratedOutdated(_asset);
            if (ok && !_isGeneratedOutdated)
            {
                _validationText = "通过";
                return;
            }

            var lines = new List<string>();
            if (!ok)
                lines.AddRange(_validationErrors);
            if (_isGeneratedOutdated)
                lines.Add("图已修改，请重新生成代码。");

            _validationText = string.Join("\n", lines);
        }

        private void AddNode(bool isComposite)
        {
            if (_asset == null)
            {
                EditorUtility.DisplayDialog("状态图编辑器", "请先选择或创建 FsmGraphAsset。", "确定");
                return;
            }

            string parentId = _breadcrumb.Count == 0 ? null : _breadcrumb[_breadcrumb.Count - 1];
            if (!string.IsNullOrEmpty(parentId) && _breadcrumb.Count >= CompositeFsmStateMaxDepth)
            {
                EditorUtility.DisplayDialog("状态图编辑器", $"组合状态最大深度为 {CompositeFsmStateMaxDepth}。", "确定");
                return;
            }

            var node = new FsmGraphNodeData
            {
                Id = Guid.NewGuid().ToString("N"),
                IsComposite = isComposite,
                StateTypeName = string.Empty,
                ClassName = isComposite ? $"Composite_{_asset.Nodes.Count}" : $"State_{_asset.Nodes.Count}",
                ChildNodeIds = Array.Empty<string>(),
                DefaultChildNodeId = string.Empty,
                Position = new Vector2(120f + _asset.Nodes.Count * 24f, 120f)
            };
            FsmGraphCodeGenerator.SyncProvisionalBinding(_asset, node);

            _asset.Nodes.Add(node);

            if (string.IsNullOrEmpty(parentId))
            {
                if (string.IsNullOrEmpty(_asset.RootNodeId))
                    _asset.RootNodeId = node.Id;
            }
            else if (_asset.TryGetNode(parentId, out FsmGraphNodeData parent))
            {
                var children = parent.ChildNodeIds != null
                    ? new List<string>(parent.ChildNodeIds)
                    : new List<string>();
                children.Add(node.Id);
                parent.ChildNodeIds = children.ToArray();
                if (string.IsNullOrEmpty(parent.DefaultChildNodeId))
                    parent.DefaultChildNodeId = node.Id;
            }

            MarkDirty();
            ReloadGraph();
        }

        private void SetSelectedAsDefaultChild()
        {
            if (_asset == null || _breadcrumb.Count == 0)
                return;

            string parentId = _breadcrumb[_breadcrumb.Count - 1];
            if (!_asset.TryGetNode(parentId, out FsmGraphNodeData parent))
                return;

            FsmGraphNodeView selected = _graphView.selection.OfType<FsmGraphNodeView>().FirstOrDefault();
            if (selected == null)
                return;

            parent.DefaultChildNodeId = selected.NodeId;
            MarkDirty();
            ReloadGraph();
        }

        private void BindTypeToSelected()
        {
            FsmGraphNodeView selected = _graphView?.selection.OfType<FsmGraphNodeView>().FirstOrDefault();
            if (selected == null || _asset == null)
                return;

            if (!_asset.TryGetNode(selected.NodeId, out FsmGraphNodeData data))
                return;

            IReadOnlyList<Type> types = FsmGraphTypeUtil.GetFsmStateTypes();
            var names = types.Select(t => t.FullName).ToList();
            names.Insert(0, "（通用组合 / 空类型）");

            int current = 0;
            if (!string.IsNullOrEmpty(data.StateTypeName))
            {
                Type currentType = Type.GetType(data.StateTypeName);
                if (currentType != null)
                {
                    int idx = names.IndexOf(currentType.FullName);
                    if (idx >= 0)
                        current = idx;
                }
            }

            var menu = new GenericMenu();
            for (int i = 0; i < names.Count; i++)
            {
                string display = names[i];
                int captured = i;
                menu.AddItem(new GUIContent(display), captured == current, () =>
                {
                    if (captured == 0)
                    {
                        data.StateTypeName = string.Empty;
                        data.IsComposite = true;
                    }
                    else
                    {
                        Type type = types[captured - 1];
                        data.StateTypeName = FsmGraphTypeUtil.GetAssemblyQualifiedName(type);
                        data.IsComposite = FsmGraphTypeUtil.IsCompositeStateType(type);
                    }

                    MarkDirty();
                    ReloadGraph();
                });
            }

            menu.ShowAsContext();
        }

        private void EnterComposite(string nodeId)
        {
            if (_asset == null || string.IsNullOrEmpty(nodeId))
                return;

            if (!_asset.TryGetNode(nodeId, out FsmGraphNodeData node) || !node.IsComposite)
                return;

            if (_breadcrumb.Count + 1 >= CompositeFsmStateMaxDepth)
            {
                EditorUtility.DisplayDialog("状态图编辑器", $"组合状态最大深度为 {CompositeFsmStateMaxDepth}。", "确定");
                return;
            }

            _graphView.SyncPositionsToAsset(_asset);
            SyncEdgesFromView();
            _breadcrumb.Add(nodeId);
            ReloadGraph();
        }

        private void NavigateUp()
        {
            if (_breadcrumb.Count == 0)
                return;

            _graphView.SyncPositionsToAsset(_asset);
            SyncEdgesFromView();
            _breadcrumb.RemoveAt(_breadcrumb.Count - 1);
            ReloadGraph();
        }

        private void SyncEdgesFromView()
        {
            if (_asset == null)
                return;

            string parentId = _breadcrumb.Count == 0 ? null : _breadcrumb[_breadcrumb.Count - 1];
            string parentKey = parentId ?? string.Empty;

            if (_asset.Edges == null)
                _asset.Edges = new List<FsmGraphEdgeData>();

            _asset.Edges.RemoveAll(e =>
            {
                if (e == null)
                    return true;

                string edgeParent = e.ParentCompositeNodeId ?? string.Empty;
                return edgeParent == parentKey;
            });

            List<(string fromId, string toId, Edge viewEdge)> viewEdges = _graphView.CollectEdges();
            for (int i = 0; i < viewEdges.Count; i++)
            {
                (string fromId, string toId, Edge viewEdge) = viewEdges[i];
                FsmGraphEdgeData edge = viewEdge.userData as FsmGraphEdgeData ?? new FsmGraphEdgeData();
                edge.FromNodeId = fromId;
                edge.ToNodeId = toId;
                edge.ParentCompositeNodeId = parentId ?? string.Empty;
                if (edge.ConditionKind == FsmGraphConditionKind.None)
                    edge.ConditionKey = edge.ConditionKey ?? string.Empty;

                viewEdge.userData = edge;
                if (viewEdge is FsmGraphEdgeView labeled)
                    labeled.SetCondition(edge);

                _asset.Edges.Add(edge);
            }
        }

        private void SyncCompositeChildrenFromLayer()
        {
            if (_asset == null || _breadcrumb.Count == 0)
                return;

            string parentId = _breadcrumb[_breadcrumb.Count - 1];
            if (!_asset.TryGetNode(parentId, out FsmGraphNodeData parent))
                return;

            var childIds = new List<string>();
            foreach (KeyValuePair<string, FsmGraphNodeView> pair in _graphView.NodeViews)
                childIds.Add(pair.Key);

            parent.ChildNodeIds = childIds.ToArray();
            if (!string.IsNullOrEmpty(parent.DefaultChildNodeId) && !childIds.Contains(parent.DefaultChildNodeId))
                parent.DefaultChildNodeId = childIds.Count > 0 ? childIds[0] : string.Empty;
        }

        private void RefreshEdgeList()
        {
            FsmGraphEdgeData previous = GetSelectedEdge();
            _layerEdges = new List<FsmGraphEdgeData>();
            if (_asset?.Edges == null)
            {
                _selectedEdgeIndex = -1;
                RefreshConditionKeyEditor();
                return;
            }

            string parentId = _breadcrumb.Count == 0 ? null : _breadcrumb[_breadcrumb.Count - 1];
            string parentKey = parentId ?? string.Empty;
            for (int i = 0; i < _asset.Edges.Count; i++)
            {
                FsmGraphEdgeData edge = _asset.Edges[i];
                if (edge == null)
                    continue;

                string edgeParent = edge.ParentCompositeNodeId ?? string.Empty;
                if (edgeParent == parentKey)
                    _layerEdges.Add(edge);
            }

            RestoreEdgeSelection(previous);
        }

        private void RestoreEdgeSelection(FsmGraphEdgeData previous)
        {
            if (previous != null)
            {
                for (int i = 0; i < _layerEdges.Count; i++)
                {
                    if (!IsSameLayerEdge(_layerEdges[i], previous))
                        continue;

                    _selectedEdgeIndex = i;
                    RefreshConditionKeyEditor();
                    return;
                }
            }

            _selectedEdgeIndex = -1;
            RefreshConditionKeyEditor();
        }

        private static bool IsSameLayerEdge(FsmGraphEdgeData left, FsmGraphEdgeData right)
        {
            if (left == null || right == null)
                return false;

            if (ReferenceEquals(left, right))
                return true;

            string leftParent = left.ParentCompositeNodeId ?? string.Empty;
            string rightParent = right.ParentCompositeNodeId ?? string.Empty;
            return left.FromNodeId == right.FromNodeId &&
                left.ToNodeId == right.ToNodeId &&
                leftParent == rightParent;
        }

        private FsmGraphEdgeData GetSelectedEdge()
        {
            if (_selectedEdgeIndex < 0 || _selectedEdgeIndex >= _layerEdges.Count)
                return null;

            return _layerEdges[_selectedEdgeIndex];
        }

        private void BindSelectedEdgeInspector()
        {
            RefreshConditionKeyEditor();
            if (_isSyncingEdgeSelection)
                return;

            SelectGraphEdge(GetSelectedEdge());
        }

        private void RefreshSelectedEdgeFromGraph()
        {
            if (_graphView == null)
                return;

            FsmGraphEdgeView selectedEdge = _graphView.selection.OfType<FsmGraphEdgeView>().FirstOrDefault();
            if (selectedEdge == null)
                return;

            if (selectedEdge.output?.node is not FsmGraphNodeView fromNode ||
                selectedEdge.input?.node is not FsmGraphNodeView toNode)
                return;

            SetSideTab(SideTabTransitions);
            SelectEdgeInList(fromNode.NodeId, toNode.NodeId);
        }

        private void SelectEdgeInList(string fromId, string toId)
        {
            for (int i = 0; i < _layerEdges.Count; i++)
            {
                FsmGraphEdgeData edge = _layerEdges[i];
                if (edge == null || edge.FromNodeId != fromId || edge.ToNodeId != toId)
                    continue;

                if (_selectedEdgeIndex == i)
                {
                    RefreshConditionKeyEditor();
                    return;
                }

                _isSyncingEdgeSelection = true;
                _selectedEdgeIndex = i;
                _isSyncingEdgeSelection = false;
                RefreshConditionKeyEditor();
                return;
            }
        }

        private void SelectGraphEdge(FsmGraphEdgeData edge)
        {
            if (_graphView == null || edge == null)
                return;

            Edge match = null;
            _graphView.edges.ForEach(viewEdge =>
            {
                if (match != null)
                    return;

                if (viewEdge?.output?.node is not FsmGraphNodeView fromNode ||
                    viewEdge.input?.node is not FsmGraphNodeView toNode)
                    return;

                if (fromNode.NodeId == edge.FromNodeId && toNode.NodeId == edge.ToNodeId)
                    match = viewEdge;
            });

            if (match == null)
                return;

            if (_graphView.selection.Contains(match) && _graphView.selection.Count == 1)
                return;

            _isSyncingEdgeSelection = true;
            _graphView.ClearSelection();
            _graphView.AddToSelection(match);
            _isSyncingEdgeSelection = false;
        }

        private void RefreshConditionKeyEditor()
        {
            FsmGraphEdgeData edge = GetSelectedEdge();
            if (edge == null)
                return;

            ApplyConditionSourceDefaults(edge);
            FsmGraphCondition.EnsureCompatibleOp(edge);
        }

        private void ApplyConditionSourceDefaults(FsmGraphEdgeData edge)
        {
            if (edge == null || edge.ConditionKind == FsmGraphConditionKind.None)
                return;

            if (edge.ConditionKind == FsmGraphConditionKind.OwnerBool)
            {
                List<string> ownerFields = FsmGraphCodeGenerator.GetOwnerFieldNames(_asset);
                if (ownerFields.Count == 0)
                    return;

                if (string.IsNullOrEmpty(edge.ConditionKey) || !ownerFields.Contains(edge.ConditionKey))
                    edge.ConditionKey = ownerFields[0];

                ApplyOwnerFieldType(edge, _asset.FindOwnerField(edge.ConditionKey));
                return;
            }

            FsmGraphCondition.EnsureCompatibleOp(edge);
        }

        private static void ApplyOwnerFieldType(FsmGraphEdgeData edge, FsmGraphOwnerFieldData field)
        {
            if (edge == null || field == null)
                return;

            edge.ConditionValueKind = field.Kind;
            FsmGraphCondition.EnsureCompatibleOp(edge);
        }

        private void OnGraphChanged()
        {
            if (_asset == null || _graphView == null)
                return;

            SyncEdgesFromView();
            RefreshEdgeList();
            RefreshConditionKeyEditor();
            ValidateAsset();
            UpdateStatusBar();
            EditorUtility.SetDirty(_asset);
        }

        private void OnGraphElementsRemoved(IEnumerable<GraphElement> elements)
        {
            // LoadLayer 清空画布时不得回写删除到 Asset
            if (_asset == null || elements == null || _graphView == null || _graphView.IsLoadingLayer)
                return;

            RecordUndo("删除状态图元素");
            bool changed = false;

            foreach (GraphElement element in elements)
            {
                if (element is FsmGraphNodeView nodeView)
                {
                    RemoveNodeFromAsset(nodeView.NodeId);
                    changed = true;
                    continue;
                }

                if (element is Edge edge &&
                    edge.output?.node is FsmGraphNodeView fromNode &&
                    edge.input?.node is FsmGraphNodeView toNode)
                {
                    RemoveEdgeFromAsset(fromNode.NodeId, toNode.NodeId);
                    changed = true;
                }
            }

            if (!changed)
                return;

            MarkDirty();
            RefreshEdgeList();
            ValidateAsset();
        }

        private void RemoveNodeFromAsset(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId))
                return;

            _asset.Nodes.RemoveAll(n => n != null && n.Id == nodeId);
            _asset.Edges.RemoveAll(e =>
                e != null && (e.FromNodeId == nodeId || e.ToNodeId == nodeId || e.ParentCompositeNodeId == nodeId));

            for (int i = 0; i < _asset.Nodes.Count; i++)
            {
                FsmGraphNodeData node = _asset.Nodes[i];
                if (node?.ChildNodeIds == null || node.ChildNodeIds.Length == 0)
                    continue;

                var children = new List<string>(node.ChildNodeIds);
                if (!children.Remove(nodeId))
                    continue;

                node.ChildNodeIds = children.ToArray();
                if (node.DefaultChildNodeId == nodeId)
                    node.DefaultChildNodeId = children.Count > 0 ? children[0] : string.Empty;
            }

            if (_asset.RootNodeId == nodeId)
                _asset.RootNodeId = _asset.Nodes.Count > 0 ? _asset.Nodes[0].Id : string.Empty;

            _breadcrumb.RemoveAll(id => id == nodeId);
        }

        private void RemoveEdgeFromAsset(string fromId, string toId)
        {
            string parentId = _breadcrumb.Count == 0 ? null : _breadcrumb[_breadcrumb.Count - 1];
            string parentKey = parentId ?? string.Empty;
            _asset.Edges.RemoveAll(e =>
            {
                if (e == null)
                    return true;

                string edgeParent = e.ParentCompositeNodeId ?? string.Empty;
                return e.FromNodeId == fromId && e.ToNodeId == toId && edgeParent == parentKey;
            });
        }

        private void NavigateToDepth(int depth)
        {
            if (depth < 0 || depth > _breadcrumb.Count)
                return;

            if (depth == _breadcrumb.Count)
                return;

            if (_asset != null && _graphView != null)
            {
                _graphView.SyncPositionsToAsset(_asset);
                SyncEdgesFromView();
            }

            if (depth == 0)
                _breadcrumb.Clear();
            else
                _breadcrumb.RemoveRange(depth, _breadcrumb.Count - depth);

            ReloadGraph();
        }

        private string GetNodeDisplayName(string nodeId)
        {
            if (_asset == null || string.IsNullOrEmpty(nodeId))
                return FsmGraphTypeUtil.ShortId(nodeId);

            if (!_asset.TryGetNode(nodeId, out FsmGraphNodeData node))
                return FsmGraphTypeUtil.ShortId(nodeId);

            if (!string.IsNullOrEmpty(node.ClassName))
                return node.ClassName;

            if (!string.IsNullOrEmpty(node.StateTypeName))
                return FsmGraphTypeUtil.GetDisplayName(node.StateTypeName);

            return node.IsComposite
                ? $"组合 {FsmGraphTypeUtil.ShortId(nodeId)}"
                : $"叶子 {FsmGraphTypeUtil.ShortId(nodeId)}";
        }

        private void UpdateLayerHint()
        {
            if (_layerHint == null)
                return;

            if (_asset == null)
            {
                _layerHint.style.display = DisplayStyle.None;
                return;
            }

            _layerHint.style.display = DisplayStyle.Flex;
            if (_breadcrumb.Count == 0)
            {
                _layerHint.text = "当前层：根层 · 新节点会加到根层";
                return;
            }

            var parts = new List<string> { "根层" };
            for (int i = 0; i < _breadcrumb.Count; i++)
                parts.Add(GetNodeDisplayName(_breadcrumb[i]));

            string current = GetNodeDisplayName(_breadcrumb[_breadcrumb.Count - 1]);
            _layerHint.text = $"当前层：{string.Join(" / ", parts)} · 新节点会加到「{current}」内部";
        }

        private void UpdateStatusBar(string extra = null)
        {
            if (_session == null)
                return;

            if (_asset == null)
            {
                string emptyContext = string.IsNullOrEmpty(extra) ? "未选择图资源" : extra;
                _session.SetPresentation("就绪", emptyContext);
                RefreshDirtyPresentation();
                return;
            }

            int nodeCount = _asset.Nodes?.Count ?? 0;
            int edgeCount = _asset.Edges?.Count ?? 0;
            int layerNodeCount = _graphView?.NodeViews.Count ?? 0;
            string layerName = _breadcrumb.Count == 0
                ? "根层"
                : GetNodeDisplayName(_breadcrumb[_breadcrumb.Count - 1]);

            string status = !string.IsNullOrEmpty(extra)
                ? extra
                : (_isGeneratedOutdated ? "需重新生成" : "就绪");
            string context = $"{_asset.name} · 节点 {nodeCount} · 边 {edgeCount} · 本层 {layerNodeCount} · {layerName}";
            _session.SetPresentation(status, context, _validationErrors.Count);
            RefreshDirtyPresentation();
        }

        private void RefreshDirtyPresentation()
        {
            bool isDirty = _asset != null && EditorUtility.IsDirty(_asset);
            titleContent = new GUIContent(isDirty ? "状态图编辑器 *" : "状态图编辑器");
            hasUnsavedChanges = isDirty;
        }

        private void RefreshPlayBarVisibility()
        {
            if (_playBarHost == null)
                return;

            _playBarHost.style.display = Application.isPlaying ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void RefreshPlaySnapshots()
        {
            RefreshPlayBarVisibility();
            if (!Application.isPlaying || !FsmManager.TryGetInstance(out FsmManager manager))
            {
                _playSnapshots = new List<FsmRuntimeSnapshot>();
                _playFsmChoices.Clear();
                _playFsmChoices.Add(NoneChoice);
                _selectedPlayFsmKey = NoneChoice;
                return;
            }

            _playSnapshots = manager.GetFsmSnapshots().ToList();
            _playFsmChoices.Clear();
            _playFsmChoices.Add(NoneChoice);
            for (int i = 0; i < _playSnapshots.Count; i++)
            {
                FsmRuntimeSnapshot snapshot = _playSnapshots[i];
                _playFsmChoices.Add($"{snapshot.OwnerTypeName}.{snapshot.Name}");
            }

            string previous = _selectedPlayFsmKey;
            if (!string.IsNullOrEmpty(previous) && _playFsmChoices.Contains(previous))
            {
                _selectedPlayFsmKey = previous;
                return;
            }

            _selectedPlayFsmKey = _playFsmChoices[0];
        }

        private void ApplyPlayHighlight()
        {
            HashSet<string> highlights = BuildHighlightSet();
            _graphView?.ApplyHighlight(highlights);
        }

        private HashSet<string> BuildHighlightSet()
        {
            var set = new HashSet<string>();
            if (!Application.isPlaying || string.IsNullOrEmpty(_selectedPlayFsmKey) || _selectedPlayFsmKey ==
                NoneChoice)
                return set;

            for (int i = 0; i < _playSnapshots.Count; i++)
            {
                FsmRuntimeSnapshot snapshot = _playSnapshots[i];
                string key = $"{snapshot.OwnerTypeName}.{snapshot.Name}";
                if (key != _selectedPlayFsmKey)
                    continue;

                for (int p = 0; p < snapshot.ActiveStatePath.Count; p++)
                    set.Add(snapshot.ActiveStatePath[p]);

                break;
            }

            return set;
        }

        private void OnPlayModeChanged(PlayModeStateChange state)
        {
            RefreshPlaySnapshots();
            ApplyPlayHighlight();
        }

        private static List<string> GetAllowedOpLabels(FsmGraphOwnerFieldKind valueKind)
        {
            var labels = new List<string>();
            for (int i = 0; i < FsmGraphCondition.AllOps.Length; i++)
            {
                FsmGraphConditionOp op = FsmGraphCondition.AllOps[i];
                if (!FsmGraphCondition.IsOpAllowed(valueKind, op))
                    continue;

                labels.Add(FsmGraphCondition.GetOpLabel(op));
            }

            return labels;
        }
    }
}
