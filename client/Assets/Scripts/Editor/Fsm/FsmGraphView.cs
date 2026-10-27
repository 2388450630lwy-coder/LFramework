using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Editor
{
    internal sealed class FsmGraphView : GraphView
    {
        public event Action<string> OnRequestEnterComposite;
        public event Action GraphChanged;
        public event Action<IEnumerable<GraphElement>> GraphElementsRemoved;
        public event Action RequestAddLeaf;
        public event Action RequestAddComposite;

        private readonly Dictionary<string, FsmGraphNodeView> _nodeViews = new();
        private string _layerParentId;
        private HashSet<string> _activePathTypes = new();
        private bool _isLoadingLayer;

        public FsmGraphView()
        {
            style.flexGrow = 1;
            style.backgroundColor = new StyleColor(new Color(0.14f, 0.14f, 0.15f));

            SetupZoom(0.15f, 2.5f);
            this.AddManipulator(new ContentDragger());
            this.AddManipulator(new SelectionDragger());
            this.AddManipulator(new RectangleSelector());

            var grid = new GridBackground();
            Insert(0, grid);
            grid.StretchToParentSize();

            graphViewChanged = OnGraphViewChanged;
        }

        public override List<Port> GetCompatiblePorts(Port startPort, NodeAdapter nodeAdapter)
        {
            var compatible = new List<Port>();
            ports.ForEach(port =>
            {
                if (port == startPort)
                    return;

                if (port.node == startPort.node)
                    return;

                if (port.direction == startPort.direction)
                    return;

                compatible.Add(port);
            });
            return compatible;
        }

        public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
        {
            evt.menu.AppendAction("添加叶子状态", _ => RequestAddLeaf?.Invoke());
            evt.menu.AppendAction("添加组合状态", _ => RequestAddComposite?.Invoke());
            evt.menu.AppendSeparator();
            base.BuildContextualMenu(evt);
        }

        public void LoadLayer(FsmGraphAsset asset, string parentCompositeNodeId, HashSet<string> highlightTypeNames)
        {
            _isLoadingLayer = true;
            try
            {
                LoadLayerInternal(asset, parentCompositeNodeId, highlightTypeNames);
            }
            finally
            {
                _isLoadingLayer = false;
            }
        }

        private void LoadLayerInternal(FsmGraphAsset asset, string parentCompositeNodeId,
            HashSet<string> highlightTypeNames)
        {
            _layerParentId = parentCompositeNodeId;
            _activePathTypes = highlightTypeNames ?? new HashSet<string>();

            DeleteElements(graphElements.ToList());
            _nodeViews.Clear();

            if (asset == null)
                return;

            List<FsmGraphNodeData> layerNodes = GetLayerNodes(asset, parentCompositeNodeId);
            for (int i = 0; i < layerNodes.Count; i++)
            {
                FsmGraphNodeData data = layerNodes[i];
                bool isRoot = string.IsNullOrEmpty(parentCompositeNodeId) && data.Id == asset.RootNodeId;
                var view = new FsmGraphNodeView(data, isRoot);
                view.RegisterCallback<MouseDownEvent>(evt =>
                {
                    if (evt.clickCount == 2 && view.IsComposite)
                    {
                        OnRequestEnterComposite?.Invoke(view.NodeId);
                        evt.StopPropagation();
                    }
                });

                ApplyHighlightToView(view, data);
                AddElement(view);
                _nodeViews[data.Id] = view;
            }

            if (asset.Edges == null)
                return;

            for (int i = 0; i < asset.Edges.Count; i++)
            {
                FsmGraphEdgeData edge = asset.Edges[i];
                if (edge == null)
                    continue;

                string edgeParent = edge.ParentCompositeNodeId ?? string.Empty;
                string layerParent = parentCompositeNodeId ?? string.Empty;
                if (edgeParent != layerParent)
                    continue;

                if (!_nodeViews.TryGetValue(edge.FromNodeId, out FsmGraphNodeView fromView))
                    continue;

                if (!_nodeViews.TryGetValue(edge.ToNodeId, out FsmGraphNodeView toView))
                    continue;

                FsmGraphEdgeView graphEdge = fromView.OutputPort.ConnectTo<FsmGraphEdgeView>(toView.InputPort);
                graphEdge.userData = edge;
                graphEdge.SetCondition(edge);
                AddElement(graphEdge);
            }

            if (_nodeViews.Count > 0)
                FrameAll();
        }

        public void ApplyHighlight(HashSet<string> highlightTypeNames)
        {
            _activePathTypes = highlightTypeNames ?? new HashSet<string>();
            foreach (KeyValuePair<string, FsmGraphNodeView> pair in _nodeViews)
                ApplyHighlightToView(pair.Value, null);
        }

        public void FrameContent()
        {
            if (_nodeViews.Count == 0)
                return;

            FrameAll();
        }

        public Dictionary<string, FsmGraphNodeView> NodeViews
        {
            get
            {
                return _nodeViews;
            }
        }

        public bool IsLoadingLayer
        {
            get
            {
                return _isLoadingLayer;
            }
        }

        public void SyncPositionsToAsset(FsmGraphAsset asset)
        {
            if (asset?.Nodes == null)
                return;

            foreach (KeyValuePair<string, FsmGraphNodeView> pair in _nodeViews)
            {
                FsmGraphNodeData data = asset.FindNode(pair.Key);
                if (data == null)
                    continue;

                Rect rect = pair.Value.GetPosition();
                data.Position = rect.position;
            }
        }

        public List<(string fromId, string toId, Edge edge)> CollectEdges()
        {
            var result = new List<(string, string, Edge)>();
            edges.ForEach(edge =>
            {
                if (edge?.output?.node is not FsmGraphNodeView fromNode)
                    return;

                if (edge.input?.node is not FsmGraphNodeView toNode)
                    return;

                result.Add((fromNode.NodeId, toNode.NodeId, edge));
            });
            return result;
        }

        public void RefreshEdgeLabels(FsmGraphAsset asset)
        {
            edges.ForEach(edge =>
            {
                if (edge is not FsmGraphEdgeView labeled)
                    return;

                FsmGraphEdgeData data = edge.userData as FsmGraphEdgeData;
                if (data == null && asset != null)
                    data = FindLayerEdge(asset, edge);

                labeled.SetCondition(data);
            });
        }

        private void ApplyHighlightToView(FsmGraphNodeView view, FsmGraphNodeData data)
        {
            bool highlighted = false;
            string typeName = view.StateTypeName;
            if (string.IsNullOrEmpty(typeName) && data != null)
                typeName = data.StateTypeName;

            if (!string.IsNullOrEmpty(typeName))
            {
                Type type = Type.GetType(typeName);
                if (type != null && _activePathTypes.Contains(type.FullName))
                    highlighted = true;
            }

            view.SetHighlighted(highlighted);
        }

        private GraphViewChange OnGraphViewChanged(GraphViewChange change)
        {
            if (_isLoadingLayer)
                return change;

            if (change.edgesToCreate != null)
            {
                for (int i = 0; i < change.edgesToCreate.Count; i++)
                    change.edgesToCreate[i] = ReplaceWithLabeledEdge(change.edgesToCreate[i]);
            }

            if (change.elementsToRemove != null && change.elementsToRemove.Count > 0)
                GraphElementsRemoved?.Invoke(change.elementsToRemove);

            GraphChanged?.Invoke();
            return change;
        }

        private static Edge ReplaceWithLabeledEdge(Edge created)
        {
            if (created is FsmGraphEdgeView labeled)
                return labeled;

            var view = new FsmGraphEdgeView();
            view.output = created.output;
            view.input = created.input;
            created.output?.Disconnect(created);
            created.input?.Disconnect(created);
            view.output?.Connect(view);
            view.input?.Connect(view);
            view.userData = created.userData;
            view.SetCondition(created.userData as FsmGraphEdgeData);
            return view;
        }

        private FsmGraphEdgeData FindLayerEdge(FsmGraphAsset asset, Edge edge)
        {
            if (asset?.Edges == null)
                return null;

            if (edge.output?.node is not FsmGraphNodeView fromNode)
                return null;

            if (edge.input?.node is not FsmGraphNodeView toNode)
                return null;

            string parentKey = _layerParentId ?? string.Empty;
            for (int i = 0; i < asset.Edges.Count; i++)
            {
                FsmGraphEdgeData data = asset.Edges[i];
                if (data == null)
                    continue;

                string edgeParent = data.ParentCompositeNodeId ?? string.Empty;
                if (data.FromNodeId == fromNode.NodeId &&
                    data.ToNodeId == toNode.NodeId &&
                    edgeParent == parentKey)
                    return data;
            }

            return null;
        }

        private static List<FsmGraphNodeData> GetLayerNodes(FsmGraphAsset asset, string parentCompositeNodeId)
        {
            var result = new List<FsmGraphNodeData>();
            if (asset.Nodes == null)
                return result;

            if (string.IsNullOrEmpty(parentCompositeNodeId))
            {
                var childIds = new HashSet<string>();
                for (int i = 0; i < asset.Nodes.Count; i++)
                {
                    FsmGraphNodeData node = asset.Nodes[i];
                    if (node?.ChildNodeIds == null)
                        continue;

                    for (int c = 0; c < node.ChildNodeIds.Length; c++)
                        childIds.Add(node.ChildNodeIds[c]);
                }

                for (int i = 0; i < asset.Nodes.Count; i++)
                {
                    FsmGraphNodeData node = asset.Nodes[i];
                    if (node == null || childIds.Contains(node.Id))
                        continue;

                    result.Add(node);
                }

                return result;
            }

            if (!asset.TryGetNode(parentCompositeNodeId, out FsmGraphNodeData parent) || parent.ChildNodeIds == null)
                return result;

            for (int i = 0; i < parent.ChildNodeIds.Length; i++)
            {
                if (asset.TryGetNode(parent.ChildNodeIds[i], out FsmGraphNodeData child))
                    result.Add(child);
            }

            return result;
        }
    }
}
