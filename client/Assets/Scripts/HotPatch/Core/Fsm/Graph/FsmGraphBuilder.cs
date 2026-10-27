using System;
using System.Collections.Generic;
using Game.Logger;

namespace Game.Core
{
    public static class FsmGraphBuilder
    {
        public static IFsm<TOwner> CreateFsm<TOwner>(FsmGraphAsset asset, string name, TOwner owner)
            where TOwner : class
        {
            if (asset == null)
            {
                GameLogger.LogError("FsmGraphBuilder.CreateFsm failed, asset is null.");
                return null;
            }

            if (!FsmManager.TryGetInstance(out FsmManager manager))
            {
                GameLogger.LogError("FsmGraphBuilder.CreateFsm failed, FsmManager not ready.");
                return null;
            }

            var errors = new List<string>();
            if (!FsmGraphValidator.Validate(asset, errors))
            {
                FsmGraphValidator.LogErrors(asset, errors);
                return null;
            }

            if (!string.IsNullOrEmpty(asset.OwnerTypeName))
            {
                Type expectedOwner = Type.GetType(asset.OwnerTypeName);
                if (expectedOwner != null && !expectedOwner.IsAssignableFrom(typeof(TOwner)))
                {
                    GameLogger.LogError($"FsmGraphBuilder owner mismatch. AssetOwner={asset.OwnerTypeName}, TOwner={typeof(TOwner).FullName}");
                    return null;
                }
            }

            var createdStates = new Dictionary<string, FsmState<TOwner>>();
            if (!TryBuildNode(asset, asset.RootNodeId, createdStates, out FsmState<TOwner> rootState))
                return null;

            var rootStates = new List<FsmState<TOwner>> { rootState };
            CollectSiblingRootStates(asset, rootState, createdStates, rootStates);

            IFsm<TOwner> fsm = manager.CreateFsm(name, owner, rootStates.ToArray());
            if (fsm == null)
                return null;

            ApplyRootEdges(asset, fsm, createdStates);
            ApplyCompositeEdges(asset, createdStates);
            return fsm;
        }

        private static void CollectSiblingRootStates<TOwner>( FsmGraphAsset asset, FsmState<TOwner> rootState,
            Dictionary<string, FsmState<TOwner>> createdStates,
            List<FsmState<TOwner>> rootStates)
            where TOwner : class
        {
            // Root FSM needs all top-level nodes that edges can transition to.
            // Convention: all nodes that are not children of any composite are root-level states.
            var childIds = new HashSet<string>();
            for (int i = 0; i < asset.Nodes.Count; i++)
            {
                FsmGraphNodeData node = asset.Nodes[i];
                if (node == null || !node.IsComposite || node.ChildNodeIds == null)
                    continue;

                for (int c = 0; c < node.ChildNodeIds.Length; c++)
                    childIds.Add(node.ChildNodeIds[c]);
            }

            for (int i = 0; i < asset.Nodes.Count; i++)
            {
                FsmGraphNodeData node = asset.Nodes[i];
                if (node == null || childIds.Contains(node.Id))
                    continue;

                if (!createdStates.TryGetValue(node.Id, out FsmState<TOwner> state))
                {
                    if (!TryBuildNode(asset, node.Id, createdStates, out state))
                        continue;
                }

                if (ReferenceEquals(state, rootState))
                    continue;

                if (!rootStates.Contains(state))
                    rootStates.Add(state);
            }
        }

        private static bool TryBuildNode<TOwner>( FsmGraphAsset asset, string nodeId, Dictionary<string,
            FsmState<TOwner>> createdStates,
            out FsmState<TOwner> state)
            where TOwner : class
        {
            state = null;

            if (createdStates.TryGetValue(nodeId, out state))
                return true;

            if (!asset.TryGetNode(nodeId, out FsmGraphNodeData node))
            {
                GameLogger.LogError($"FsmGraphBuilder missing node. Id={nodeId}");
                return false;
            }

            if (!TryCreateStateInstance(node, out state))
                return false;

            createdStates[nodeId] = state;

            if (!node.IsComposite)
                return true;

            if (state is not CompositeFsmState<TOwner> composite)
            {
                GameLogger.LogError($"FsmGraphBuilder node marked composite but type is not CompositeFsmState. Id={nodeId}, Type={state.GetType().Name}");
                return false;
            }

            var children = new List<FsmState<TOwner>>();
            FsmState<TOwner> defaultChild = null;

            for (int i = 0; i < node.ChildNodeIds.Length; i++)
            {
                string childId = node.ChildNodeIds[i];
                if (!TryBuildNode(asset, childId, createdStates, out FsmState<TOwner> childState))
                    return false;

                children.Add(childState);
                if (childId == node.DefaultChildNodeId)
                    defaultChild = childState;
            }

            if (defaultChild == null)
            {
                GameLogger.LogError($"FsmGraphBuilder default child missing. CompositeId={nodeId}");
                return false;
            }

            if (!composite.ConfigureChildren(defaultChild, children))
                return false;

            return true;
        }

        private static bool TryCreateStateInstance<TOwner>(FsmGraphNodeData node, out FsmState<TOwner> state)
            where TOwner : class
        {
            state = null;

            Type stateType;
            if (node.IsComposite && string.IsNullOrEmpty(node.StateTypeName))
            {
                stateType = typeof(GraphCompositeState<TOwner>);
            }
            else
            {
                stateType = Type.GetType(node.StateTypeName);
                if (stateType == null)
                {
                    GameLogger.LogError($"FsmGraphBuilder type not found. Type={node.StateTypeName}");
                    return false;
                }
            }

            object instance;
            try
            {
                instance = Activator.CreateInstance(stateType);
            }
            catch (Exception error)
            {
                GameLogger.LogError($"FsmGraphBuilder CreateInstance failed. Type={stateType.FullName}, Error={error}");
                return false;
            }

            state = instance as FsmState<TOwner>;
            if (state == null)
            {
                GameLogger.LogError($"FsmGraphBuilder type is not FsmState<{typeof(TOwner).Name}>. Type={stateType.FullName}");
                return false;
            }

            return true;
        }

        private static void ApplyRootEdges<TOwner>( FsmGraphAsset asset, IFsm<TOwner> fsm, Dictionary<string,
            FsmState<TOwner>> createdStates)
            where TOwner : class
        {
            if (asset.Edges == null)
                return;

            for (int i = 0; i < asset.Edges.Count; i++)
            {
                FsmGraphEdgeData edge = asset.Edges[i];
                if (edge == null || !string.IsNullOrEmpty(edge.ParentCompositeNodeId))
                    continue;

                if (!TryResolveEdgeTypes(edge, createdStates, out Type fromType, out Type toType))
                    continue;

                Func<IFsm<TOwner>, bool> condition = BuildEdgeCondition<TOwner>(edge);
                fsm.AddTransition(fromType, toType, condition);
            }
        }

        private static void ApplyCompositeEdges<TOwner>( FsmGraphAsset asset, Dictionary<string,
            FsmState<TOwner>> createdStates)
            where TOwner : class
        {
            if (asset.Edges == null)
                return;

            for (int i = 0; i < asset.Edges.Count; i++)
            {
                FsmGraphEdgeData edge = asset.Edges[i];
                if (edge == null || string.IsNullOrEmpty(edge.ParentCompositeNodeId))
                    continue;

                if (!createdStates.TryGetValue(edge.ParentCompositeNodeId, out FsmState<TOwner> parentState))
                    continue;

                if (parentState is not CompositeFsmState<TOwner> composite)
                    continue;

                if (!TryResolveEdgeTypes(edge, createdStates, out Type fromType, out Type toType))
                    continue;

                Func<IFsm<TOwner>, bool> condition = BuildEdgeCondition<TOwner>(edge);
                composite.AddChildTransition(fromType, toType, condition);
            }
        }

        private static Func<IFsm<TOwner>, bool> BuildEdgeCondition<TOwner>(FsmGraphEdgeData edge)
            where TOwner : class
        {
            return FsmGraphCondition.Build<TOwner>( edge.ConditionKind, edge.ConditionKey, edge.ConditionValueKind,
                edge.ConditionOp,
                edge.ConditionCompareValue);
        }

        private static bool TryResolveEdgeTypes<TOwner>( FsmGraphEdgeData edge, Dictionary<string,
            FsmState<TOwner>> createdStates, out Type fromType,
            out Type toType)
            where TOwner : class
        {
            fromType = null;
            toType = null;

            if (!createdStates.TryGetValue(edge.FromNodeId, out FsmState<TOwner> fromState) ||
                !createdStates.TryGetValue(edge.ToNodeId, out FsmState<TOwner> toState))
            {
                GameLogger.LogError( $"FsmGraphBuilder edge unresolved. From={edge.FromNodeId}, To={edge.ToNodeId}");
                return false;
            }

            fromType = fromState.GetType();
            toType = toState.GetType();
            return true;
        }
    }
}
