using System.Collections.Generic;
using System.Text;
using Game.Core;

namespace Game.Editor
{
    internal static class FsmGraphCodeTemplates
    {
        public static string BuildOwnerUserFile(string ns, string className)
        {
            var sb = new StringBuilder();
            sb.AppendLine("// 手写 Owner：重新生成时不会覆盖。");
            sb.AppendLine("// 额外逻辑写这里；图编辑器里添加的字段会生成到对应的 Gen 文件。");
            sb.AppendLine();
            sb.AppendLine($"namespace {ns}");
            sb.AppendLine("{");
            sb.AppendLine($"    public partial class {className}");
            sb.AppendLine("    {");
            sb.AppendLine("    }");
            sb.AppendLine("}");
            return sb.ToString();
        }

        public static string BuildCombinedGenFile(string ns, string factoryClassName, string ownerType, string ownerClassName,
            bool includeOwner, FsmGraphAsset asset, Dictionary<string, string> classNames)
        {
            var sb = new StringBuilder();
            AppendGenHeader(sb);
            sb.AppendLine("using System.Collections.Generic;");
            sb.AppendLine("using Game.Core;");
            sb.AppendLine("using Game.Logger;");
            sb.AppendLine();
            sb.AppendLine($"namespace {ns}");
            sb.AppendLine("{");

            if (includeOwner && !string.IsNullOrEmpty(ownerClassName))
            {
                AppendOwnerGenClass(sb, ownerClassName, asset.OwnerFields);
                sb.AppendLine();
            }

            if (asset.Nodes != null)
            {
                for (int i = 0; i < asset.Nodes.Count; i++)
                {
                    FsmGraphNodeData node = asset.Nodes[i];
                    if (node == null || !classNames.TryGetValue(node.Id, out string className))
                        continue;

                    if (node.IsComposite)
                        AppendCompositeGenClass(sb, className, ownerType, node, asset, classNames);
                    else
                        AppendLeafGenClass(sb, className, ownerType, node, asset, classNames);

                    sb.AppendLine();
                }
            }

            AppendFactoryClass(sb, factoryClassName, ownerType, asset, classNames);
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static void AppendOwnerGenClass(StringBuilder sb, string className,
            IReadOnlyList<FsmGraphOwnerFieldData> fields)
        {
            sb.AppendLine($"    public partial class {className}");
            sb.AppendLine("    {");

            if (fields != null)
            {
                for (int i = 0; i < fields.Count; i++)
                {
                    FsmGraphOwnerFieldData field = fields[i];
                    if (field == null || string.IsNullOrWhiteSpace(field.Name))
                        continue;

                    string typeName = GetOwnerFieldKindLabel(field.Kind);
                    sb.AppendLine($"        public {typeName} {field.Name};");
                }
            }

            sb.AppendLine("    }");
        }

        public static string GetOwnerFieldKindLabel(FsmGraphOwnerFieldKind kind)
        {
            switch (kind)
            {
                case FsmGraphOwnerFieldKind.Int:
                    return "int";
                case FsmGraphOwnerFieldKind.Float:
                    return "float";
                case FsmGraphOwnerFieldKind.String:
                    return "string";
                default:
                    return "bool";
            }
        }

        public static FsmGraphOwnerFieldKind ParseOwnerFieldKind(string label)
        {
            switch (label)
            {
                case "int":
                    return FsmGraphOwnerFieldKind.Int;
                case "float":
                    return FsmGraphOwnerFieldKind.Float;
                case "string":
                    return FsmGraphOwnerFieldKind.String;
                default:
                    return FsmGraphOwnerFieldKind.Bool;
            }
        }

        public static string BuildUserFile(string ns, string className, string ownerType, bool isComposite)
        {
            string baseType = isComposite
                ? $"CompositeFsmState<{ownerType}>"
                : $"FsmState<{ownerType}>";

            var sb = new StringBuilder();
            sb.AppendLine("// 手写逻辑文件：重新生成时不会覆盖。");
            sb.AppendLine("using Game.Core;");
            sb.AppendLine();
            sb.AppendLine($"namespace {ns}");
            sb.AppendLine("{");
            sb.AppendLine($"    public partial class {className} : {baseType}");
            sb.AppendLine("    {");

            if (isComposite)
            {
                sb.AppendLine($"        protected override void OnCompositeEnter(IFsm<{ownerType}> fsm)");
                sb.AppendLine("        {");
                sb.AppendLine("        }");
                sb.AppendLine();
                sb.AppendLine(
                    $"        protected override void OnCompositeUpdate(IFsm<{ownerType}> fsm, float elapseSeconds, float realElapseSeconds)");
                sb.AppendLine("        {");
                sb.AppendLine("        }");
                sb.AppendLine();
                sb.AppendLine($"        protected override void OnCompositeLeave(IFsm<{ownerType}> fsm, bool isShutdown)");
                sb.AppendLine("        {");
                sb.AppendLine("        }");
            }
            else
            {
                sb.AppendLine($"        protected override void OnEnter(IFsm<{ownerType}> fsm)");
                sb.AppendLine("        {");
                sb.AppendLine("        }");
                sb.AppendLine();
                sb.AppendLine(
                    $"        protected override void OnUpdate(IFsm<{ownerType}> fsm, float elapseSeconds, float realElapseSeconds)");
                sb.AppendLine("        {");
                sb.AppendLine("        }");
                sb.AppendLine();
                sb.AppendLine($"        protected override void OnLeave(IFsm<{ownerType}> fsm, bool isShutdown)");
                sb.AppendLine("        {");
                sb.AppendLine("        }");
            }

            sb.AppendLine("    }");
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static void AppendLeafGenClass(StringBuilder sb, string className, string ownerType,
            FsmGraphNodeData node, FsmGraphAsset asset,
            Dictionary<string, string> classNames)
        {
            sb.AppendLine($"    public partial class {className}");
            sb.AppendLine("    {");
            sb.AppendLine($"        internal void RegisterOutgoingTransitions(IFsm<{ownerType}> fsm)");
            sb.AppendLine("        {");
            AppendRootOutgoingTransitions(sb, ownerType, node, asset, classNames, "            ");
            sb.AppendLine("        }");
            sb.AppendLine("    }");
        }

        private static void AppendCompositeGenClass(StringBuilder sb, string className, string ownerType,
            FsmGraphNodeData node, FsmGraphAsset asset,
            Dictionary<string, string> classNames)
        {
            sb.AppendLine($"    public partial class {className}");
            sb.AppendLine("    {");

            var childParams = new List<string>();
            var childArgs = new List<string>();
            string defaultParamName = "defaultChild";
            if (!string.IsNullOrEmpty(node.DefaultChildNodeId) &&
                classNames.TryGetValue(node.DefaultChildNodeId, out string defaultClass))
            {
                defaultParamName = ToParamName(defaultClass);
                childParams.Add($"{defaultClass} {defaultParamName}");
            }

            if (node.ChildNodeIds != null)
            {
                for (int i = 0; i < node.ChildNodeIds.Length; i++)
                {
                    string childId = node.ChildNodeIds[i];
                    if (childId == node.DefaultChildNodeId)
                        continue;

                    if (!classNames.TryGetValue(childId, out string childClass))
                        continue;

                    string paramName = ToParamName(childClass);
                    childParams.Add($"{childClass} {paramName}");
                    childArgs.Add(paramName);
                }
            }

            sb.AppendLine($"        internal void ApplyGeneratedStructure({string.Join(", ", childParams)})");
            sb.AppendLine("        {");
            sb.AppendLine($"            var children = new List<FsmState<{ownerType}>>();");
            sb.AppendLine($"            children.Add({defaultParamName});");
            for (int i = 0; i < childArgs.Count; i++)
                sb.AppendLine($"            children.Add({childArgs[i]});");

            sb.AppendLine($"            ConfigureChildren({defaultParamName}, children);");
            AppendChildTransitions(sb, ownerType, node, asset, classNames, "            ");
            sb.AppendLine("        }");
            sb.AppendLine();
            sb.AppendLine($"        internal void RegisterOutgoingTransitions(IFsm<{ownerType}> fsm)");
            sb.AppendLine("        {");
            AppendRootOutgoingTransitions(sb, ownerType, node, asset, classNames, "            ");
            sb.AppendLine("        }");
            sb.AppendLine("    }");
        }

        private static void AppendFactoryClass(StringBuilder sb, string factoryClassName, string ownerType, FsmGraphAsset asset,
            Dictionary<string, string> classNames)
        {
            sb.AppendLine($"    public static class {factoryClassName}");
            sb.AppendLine("    {");
            sb.AppendLine($"        public static IFsm<{ownerType}> Create(string name, {ownerType} owner)");
            sb.AppendLine("        {");
            sb.AppendLine("            if (!FsmManager.TryGetInstance(out FsmManager manager))");
            sb.AppendLine("            {");
            sb.AppendLine(
                $"                GameLogger.LogError(\"{factoryClassName}.Create failed, FsmManager not ready.\");");
            sb.AppendLine("                return null;");
            sb.AppendLine("            }");
            sb.AppendLine();

            // Create all state instances
            for (int i = 0; i < asset.Nodes.Count; i++)
            {
                FsmGraphNodeData node = asset.Nodes[i];
                if (node == null || !classNames.TryGetValue(node.Id, out string className))
                    continue;

                string varName = ToParamName(className);
                sb.AppendLine($"            var {varName} = new {className}();");
            }

            sb.AppendLine();

            // Apply composite structure bottom-up: process nodes with no composite children first
            List<string> compositeOrder = BuildCompositeConfigureOrder(asset);
            for (int i = 0; i < compositeOrder.Count; i++)
            {
                string nodeId = compositeOrder[i];
                if (!asset.TryGetNode(nodeId, out FsmGraphNodeData node) || !node.IsComposite)
                    continue;

                if (!classNames.TryGetValue(nodeId, out string className))
                    continue;

                string varName = ToParamName(className);
                var args = new List<string>();
                if (!string.IsNullOrEmpty(node.DefaultChildNodeId) &&
                    classNames.TryGetValue(node.DefaultChildNodeId, out string defaultClass))
                    args.Add(ToParamName(defaultClass));

                if (node.ChildNodeIds != null)
                {
                    for (int c = 0; c < node.ChildNodeIds.Length; c++)
                    {
                        string childId = node.ChildNodeIds[c];
                        if (childId == node.DefaultChildNodeId)
                            continue;

                        if (classNames.TryGetValue(childId, out string childClass))
                            args.Add(ToParamName(childClass));
                    }
                }

                sb.AppendLine($"            {varName}.ApplyGeneratedStructure({string.Join(", ", args)});");
            }

            sb.AppendLine();

            HashSet<string> rootIds = FsmGraphCodeGenerator.GetRootLevelNodeIds(asset);
            var rootVars = new List<string>();
            if (classNames.TryGetValue(asset.RootNodeId, out string rootClass))
                rootVars.Add(ToParamName(rootClass));

            foreach (string rootId in rootIds)
            {
                if (rootId == asset.RootNodeId)
                    continue;

                if (classNames.TryGetValue(rootId, out string siblingClass))
                    rootVars.Add(ToParamName(siblingClass));
            }

            sb.AppendLine($"            IFsm<{ownerType}> fsm = manager.CreateFsm(name, owner, {string.Join(", ", rootVars)});");
            sb.AppendLine("            if (fsm == null)");
            sb.AppendLine("                return null;");
            sb.AppendLine();

            foreach (string rootId in rootIds)
            {
                if (!classNames.TryGetValue(rootId, out string className))
                    continue;

                sb.AppendLine($"            {ToParamName(className)}.RegisterOutgoingTransitions(fsm);");
            }

            sb.AppendLine("            return fsm;");
            sb.AppendLine("        }");
            sb.AppendLine();

            string rootStartType = null;
            if (classNames.TryGetValue(asset.RootNodeId, out string rootStartClass))
                rootStartType = rootStartClass;
            if (!string.IsNullOrEmpty(rootStartType))
            {
                sb.AppendLine($"        public static IFsm<{ownerType}> CreateAndStart(string name, {ownerType} owner)");
                sb.AppendLine("        {");
                sb.AppendLine($"            IFsm<{ownerType}> fsm = Create(name, owner);");
                sb.AppendLine("            if (fsm == null)");
                sb.AppendLine("                return null;");
                sb.AppendLine();
                sb.AppendLine($"            fsm.Start<{rootStartType}>();");
                sb.AppendLine("            return fsm;");
                sb.AppendLine("        }");
            }

            sb.AppendLine("    }");
        }

        private static void AppendGenHeader(StringBuilder sb)
        {
            sb.AppendLine("// <auto-generated>");
            sb.AppendLine("// 由状态图编辑器生成，重新生成时会覆盖。请勿手改。");
            sb.AppendLine("// </auto-generated>");
        }

        private static void AppendRootOutgoingTransitions(StringBuilder sb, string ownerType,
            FsmGraphNodeData fromNode, FsmGraphAsset asset,
            Dictionary<string, string> classNames,
            string indent)
        {
            if (asset.Edges == null)
                return;

            for (int i = 0; i < asset.Edges.Count; i++)
            {
                FsmGraphEdgeData edge = asset.Edges[i];
                if (edge == null || edge.FromNodeId != fromNode.Id)
                    continue;

                if (!string.IsNullOrEmpty(edge.ParentCompositeNodeId))
                    continue;

                if (!classNames.TryGetValue(edge.ToNodeId, out string toClass))
                    continue;

                string condition = FsmGraphCodeGenerator.BuildConditionExpression(ownerType, edge);
                sb.AppendLine(
                    $"{indent}fsm.AddTransition(typeof({classNames[fromNode.Id]}), typeof({toClass}), {condition});");
            }
        }

        private static void AppendChildTransitions(StringBuilder sb, string ownerType, FsmGraphNodeData parent, FsmGraphAsset asset,
            Dictionary<string, string> classNames, string indent)
        {
            if (asset.Edges == null)
                return;

            for (int i = 0; i < asset.Edges.Count; i++)
            {
                FsmGraphEdgeData edge = asset.Edges[i];
                if (edge == null)
                    continue;

                if (edge.ParentCompositeNodeId != parent.Id)
                    continue;

                if (!classNames.TryGetValue(edge.FromNodeId, out string fromClass))
                    continue;

                if (!classNames.TryGetValue(edge.ToNodeId, out string toClass))
                    continue;

                string condition = FsmGraphCodeGenerator.BuildConditionExpression(ownerType, edge);
                sb.AppendLine($"{indent}AddChildTransition(typeof({fromClass}), typeof({toClass}), {condition});");
            }
        }

        private static List<string> BuildCompositeConfigureOrder(FsmGraphAsset asset)
        {
            // Children composites before parents.
            var result = new List<string>();
            var visiting = new HashSet<string>();
            var visited = new HashSet<string>();

            void Visit(string nodeId)
            {
                if (string.IsNullOrEmpty(nodeId) || visited.Contains(nodeId))
                    return;

                if (!visiting.Add(nodeId))
                    return;

                if (!asset.TryGetNode(nodeId, out FsmGraphNodeData node))
                {
                    visiting.Remove(nodeId);
                    return;
                }

                if (node.IsComposite && node.ChildNodeIds != null)
                {
                    for (int i = 0; i < node.ChildNodeIds.Length; i++)
                        Visit(node.ChildNodeIds[i]);
                }

                visiting.Remove(nodeId);
                visited.Add(nodeId);
                if (node.IsComposite)
                    result.Add(nodeId);
            }

            for (int i = 0; i < asset.Nodes.Count; i++)
            {
                FsmGraphNodeData node = asset.Nodes[i];
                if (node != null && node.IsComposite)
                    Visit(node.Id);
            }

            return result;
        }

        private static string ToParamName(string className)
        {
            if (string.IsNullOrEmpty(className))
                return "state";

            string name = className;
            if (name.Length == 1)
                return char.ToLowerInvariant(name[0]).ToString();

            return char.ToLowerInvariant(name[0]) + name.Substring(1);
        }
    }
}
