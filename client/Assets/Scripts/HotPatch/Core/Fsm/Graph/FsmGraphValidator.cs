using System;
using System.Collections.Generic;
using Game.Logger;

namespace Game.Core
{
    public static class FsmGraphValidator
    {
        private const int MaxDepth = CompositeFsmStateMaxDepth;

        // Keep aligned with CompositeFsmState.MaxCompositeDepth without open generic constraints.
        private const int CompositeFsmStateMaxDepth = 8;

        public static bool Validate(FsmGraphAsset asset, List<string> errors)
        {
            if (errors == null)
                errors = new List<string>();

            errors.Clear();

            if (asset == null)
            {
                errors.Add("Asset is null.");
                return false;
            }

            if (asset.Nodes == null || asset.Nodes.Count == 0)
            {
                errors.Add("Graph has no nodes.");
                return false;
            }

            if (string.IsNullOrEmpty(asset.RootNodeId) || !asset.TryGetNode(asset.RootNodeId, out _))
                errors.Add("RootNodeId is missing or invalid.");

            var idSet = new HashSet<string>();
            for (int i = 0; i < asset.Nodes.Count; i++)
            {
                FsmGraphNodeData node = asset.Nodes[i];
                if (node == null)
                {
                    errors.Add($"Node[{i}] is null.");
                    continue;
                }

                if (string.IsNullOrEmpty(node.Id))
                {
                    errors.Add($"Node[{i}] has empty Id.");
                    continue;
                }

                if (!idSet.Add(node.Id))
                    errors.Add($"Duplicate node Id={node.Id}.");

                ValidateNode(asset, node, errors);
            }

            ValidateDepth(asset, errors);
            ValidateEdges(asset, idSet, errors);

            return errors.Count == 0;
        }

        public static void LogErrors(FsmGraphAsset asset, List<string> errors)
        {
            if (errors == null || errors.Count == 0)
                return;

            string assetName = asset != null ? asset.name : "null";
            for (int i = 0; i < errors.Count; i++)
                GameLogger.LogError($"FsmGraph validate failed. Asset={assetName}, Error={errors[i]}");
        }

        private static void ValidateNode(FsmGraphAsset asset, FsmGraphNodeData node, List<string> errors)
        {
            bool hasType = !string.IsNullOrEmpty(node.StateTypeName);
            bool hasClassName = !string.IsNullOrEmpty(node.ClassName);

            if (!node.IsComposite && !hasType && !hasClassName)
            {
                errors.Add($"Node[{node.Id}] leaf requires ClassName or StateTypeName.");
            }

            if (hasType)
            {
                Type stateType = Type.GetType(node.StateTypeName);
                // 类名已填但类型尚未生成/编译时，允许通过（编辑期）
                if (stateType == null && !hasClassName)
                    errors.Add($"Node[{node.Id}] type not found: {node.StateTypeName}");
            }

            if (!node.IsComposite)
                return;

            if (node.ChildNodeIds == null || node.ChildNodeIds.Length == 0)
            {
                errors.Add($"Composite[{node.Id}] has no children.");
                return;
            }

            var childSet = new HashSet<string>();
            for (int i = 0; i < node.ChildNodeIds.Length; i++)
            {
                string childId = node.ChildNodeIds[i];
                if (string.IsNullOrEmpty(childId))
                {
                    errors.Add($"Composite[{node.Id}] has empty child id.");
                    continue;
                }

                if (!childSet.Add(childId))
                    errors.Add($"Composite[{node.Id}] duplicate child={childId}.");

                if (!asset.TryGetNode(childId, out _))
                    errors.Add($"Composite[{node.Id}] missing child={childId}.");
            }

            if (string.IsNullOrEmpty(node.DefaultChildNodeId) || !childSet.Contains(node.DefaultChildNodeId))
                errors.Add($"Composite[{node.Id}] DefaultChildNodeId invalid.");

            int emptyCompositeCount = 0;
            for (int i = 0; i < node.ChildNodeIds.Length; i++)
            {
                if (!asset.TryGetNode(node.ChildNodeIds[i], out FsmGraphNodeData child))
                    continue;

                if (child.IsComposite && string.IsNullOrEmpty(child.StateTypeName))
                    emptyCompositeCount++;
            }

            if (emptyCompositeCount > 1)
            {
                errors.Add(
                    $"Composite[{node.Id}] has multiple GraphComposite children without StateTypeName; " +
                    "bind unique types for siblings.");
            }
        }

        private static void ValidateDepth(FsmGraphAsset asset, List<string> errors)
        {
            if (string.IsNullOrEmpty(asset.RootNodeId) || !asset.TryGetNode(asset.RootNodeId,
                out FsmGraphNodeData root))
                return;

            int depth = CalculateDepth(asset, root, 1, new HashSet<string>());
            if (depth > MaxDepth)
                errors.Add($"Graph depth={depth} exceeds MaxCompositeDepth={MaxDepth}.");
        }

        private static int CalculateDepth( FsmGraphAsset asset, FsmGraphNodeData node, int currentDepth,
            HashSet<string> visiting)
        {
            if (node == null || !node.IsComposite || node.ChildNodeIds == null)
                return currentDepth;

            if (!visiting.Add(node.Id))
                return currentDepth;

            int maxDepth = currentDepth;
            for (int i = 0; i < node.ChildNodeIds.Length; i++)
            {
                if (!asset.TryGetNode(node.ChildNodeIds[i], out FsmGraphNodeData child))
                    continue;

                int childDepth = CalculateDepth(asset, child, currentDepth + 1, visiting);
                if (childDepth > maxDepth)
                    maxDepth = childDepth;
            }

            visiting.Remove(node.Id);
            return maxDepth;
        }

        private static void ValidateEdges(FsmGraphAsset asset, HashSet<string> idSet, List<string> errors)
        {
            if (asset.Edges == null)
                return;

            for (int i = 0; i < asset.Edges.Count; i++)
            {
                FsmGraphEdgeData edge = asset.Edges[i];
                if (edge == null)
                {
                    errors.Add($"Edge[{i}] is null.");
                    continue;
                }

                if (!idSet.Contains(edge.FromNodeId) || !idSet.Contains(edge.ToNodeId))
                {
                    errors.Add($"Edge[{i}] references missing node.");
                    continue;
                }

                if (!string.IsNullOrEmpty(edge.ParentCompositeNodeId) && !idSet.Contains(edge.ParentCompositeNodeId))
                    errors.Add($"Edge[{i}] ParentCompositeNodeId missing.");

                if (edge.ConditionKind != FsmGraphConditionKind.None && string.IsNullOrEmpty(edge.ConditionKey))
                {
                    errors.Add($"边[{i}] 条件 Key 为空。");
                    continue;
                }

                ValidateEdgeCondition(asset, edge, i, errors);
            }
        }

        private static void ValidateEdgeCondition( FsmGraphAsset asset, FsmGraphEdgeData edge, int index,
            List<string> errors)
        {
            if (edge.ConditionKind == FsmGraphConditionKind.None)
                return;

            if (!FsmGraphCondition.IsOpAllowed(edge.ConditionValueKind, edge.ConditionOp))
            {
                errors.Add( $"边[{index}] 比较 {edge.ConditionOp} 不能用于 {edge.ConditionValueKind}。");
            }

            if (FsmGraphCondition.NeedsCompareValue(edge.ConditionOp) &&
                !FsmGraphCondition.TryParseCompareValue(edge.ConditionValueKind, edge.ConditionCompareValue, out _))
            {
                errors.Add( $"边[{index}] 比较值无效：{edge.ConditionCompareValue}，类型应为 {edge.ConditionValueKind}。");
            }

            if (edge.ConditionKind == FsmGraphConditionKind.OwnerBool)
            {
                ValidateOwnerCondition(asset, edge, index, errors);
                return;
            }

            if (edge.ConditionKind != FsmGraphConditionKind.BlackboardBool)
                return;

            FsmGraphOwnerFieldData ownerField = asset.FindOwnerField(edge.ConditionKey);
            if (ownerField != null && ownerField.Kind != edge.ConditionValueKind)
            {
                errors.Add(
                    $"边[{index}] 黑板 Key「{edge.ConditionKey}」与 Owner 字段类型不一致" +
                    $"（Owner={ownerField.Kind}，条件={edge.ConditionValueKind}）。");
            }
        }

        private static void ValidateOwnerCondition( FsmGraphAsset asset, FsmGraphEdgeData edge, int index,
            List<string> errors)
        {
            FsmGraphOwnerFieldData field = asset.FindOwnerField(edge.ConditionKey);
            if (field == null)
            {
                errors.Add( $"边[{index}] Owner 字段不存在：{edge.ConditionKey}。请先在「图设置」添加字段。");
                return;
            }

            if (field.Kind != edge.ConditionValueKind)
            {
                errors.Add(
                    $"边[{index}] Owner 字段 {edge.ConditionKey} 类型为 {field.Kind}，" +
                    $"与条件类型 {edge.ConditionValueKind} 不一致。");
            }
        }
    }
}
