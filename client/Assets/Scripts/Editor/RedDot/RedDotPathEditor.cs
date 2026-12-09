using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Core;
using Game.Editor.Common;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    public sealed class RedDotPathEditor : GameEditorWindow
    {
        private const string MenuPath = "游戏框架/红点/红点路径编辑器";
        private const string WindowTitle = "红点路径编辑器";
        private const string PathDefinitionGuidKey = "RedDot.PathDefinition.GUID";
        private const float ToolbarAssetWidth = 220f;
        private const float ToolbarButtonWidth = 50f;
        private const float SearchFieldWidth = 160f;
        private const float ClearSearchButtonWidth = 20f;
        private const float TreeRowHeight = 19f;
        private const float TreeIndentWidth = 14f;
        private const float ExpandButtonWidth = 14f;
        private const float ExpandButtonHeight = 17f;
        private const float AddFormNameHeight = 48f;
        private const double StatusDurationSeconds = 2.5d;
        private const int MaxDialogErrorCount = 15;

        private static readonly Color SelectionColor = new Color(0.22f, 0.42f, 0.72f, 0.45f);

        private readonly Dictionary<string, TreeNode> _nodeMap = new();
        private readonly HashSet<string> _collapsedPaths = new();

        private EditorSession _session;
        private RedDotPathDefinition _definition;
        private Vector2 _treeScroll;
        private Vector2 _detailScroll;
        private string _search = string.Empty;
        private string _addName = string.Empty;
        private string _addComment = string.Empty;
        private string _addParent = string.Empty;
        private TreeNode _root;
        private string _selectedPath;
        private string _status = "就绪";
        private double _statusUntil;
        private int _visibleRows;
        private int _errorCount;
        private bool _isDirty;

        protected override bool HasLeftPane => _definition != null;

        protected override Vector2 MinWindowSize => new Vector2(960f, 600f);

        protected override IEditorSession Session => _session;

        private TreeNode SelectedNode
        {
            get
            {
                if (string.IsNullOrEmpty(_selectedPath))
                    return null;

                return _nodeMap.TryGetValue(_selectedPath, out TreeNode node) ? node : null;
            }
        }

        [MenuItem(MenuPath, false, 10)]
        public static void Open()
        {
            RedDotPathEditor window = GetWindow<RedDotPathEditor>();
            window.titleContent = new GUIContent(WindowTitle);
            window.minSize = window.MinWindowSize;
        }

        public override void SaveChanges()
        {
            SaveDefinition();
            base.SaveChanges();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            _session ??= new EditorSession(() => _isDirty);
            string guid = EditorPrefs.GetString(PathDefinitionGuidKey, string.Empty);
            if (string.IsNullOrEmpty(guid))
                return;

            _definition = AssetDatabase.LoadAssetAtPath<RedDotPathDefinition>(AssetDatabase.GUIDToAssetPath(guid));
        }

        protected override void DrawToolbar()
        {
            HandleSaveHotkey();
            EditorToolbar.Draw(DrawToolbarActions, DrawToolbarSearch);
        }

        protected override void DrawLeftPane()
        {
            RebuildTree();
            _treeScroll = EditorGUILayout.BeginScrollView(_treeScroll);
            _visibleRows = 0;
            if (_root != null)
            {
                foreach (TreeNode child in _root.Children)
                    DrawNodeRow(child);
            }

            if (_definition.Paths.Count > 0 && _visibleRows == 0 && !string.IsNullOrEmpty(_search))
                EditorGUILayout.HelpBox($"没有匹配 \"{_search}\" 的路径。", MessageType.Info);

            EditorGUILayout.EndScrollView();
        }

        protected override void DrawContent()
        {
            if (_definition == null)
            {
                EditorGUILayout.HelpBox("尚未分配 RedDotPathDefinition。在 Project 中右键 Create → Game → RedDot Path Definition，或点工具栏「创建」。",
                    MessageType.Info);
                return;
            }

            _detailScroll = EditorGUILayout.BeginScrollView(_detailScroll);
            TreeNode selectedNode = SelectedNode;
            if (selectedNode != null && selectedNode.Index >= 0)
                DrawNodeInspector(selectedNode);

            DrawAddForm();
            EditorGUILayout.EndScrollView();
        }

        protected override void DrawStatusBar()
        {
            string context = _definition == null ? "未选择路径定义"
                : $"{_definition.name} · 共 {_definition.Paths.Count} 条 · 可见 {_visibleRows}";
            _session.SetPresentation(CurrentStatus(), context, _errorCount);
            bool isDirty = _definition != null && _isDirty;
            titleContent = new GUIContent(isDirty ? WindowTitle + " *" : WindowTitle);
            hasUnsavedChanges = isDirty;
            EditorStatusBar.Draw(Session);
        }

        private void DrawToolbarActions()
        {
            EditorGUI.BeginChangeCheck();
            RedDotPathDefinition definition = EditorToolbar.ObjectField(_definition, ToolbarAssetWidth);
            if (EditorGUI.EndChangeCheck())
                SetDefinition(definition);

            if (_definition == null)
            {
                if (EditorToolbar.Button("创建", ToolbarButtonWidth))
                    CreateDefinition();

                return;
            }

            EditorToolbar.Space();
            using (new EditorGUI.DisabledScope(!_isDirty))
            {
                if (EditorToolbar.Button("保存", ToolbarButtonWidth))
                    SaveDefinition();
            }

            if (EditorToolbar.Button("校验", ToolbarButtonWidth))
                ValidatePaths();

            using (new EditorGUI.DisabledScope(_definition.Paths.Count == 0))
            {
                if (EditorToolbar.Button("生成", ToolbarButtonWidth))
                    GenerateAll();
            }
        }

        private void DrawToolbarSearch()
        {
            if (_definition == null)
                return;

            _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField, GUILayout.Width(SearchFieldWidth));
            if (string.IsNullOrEmpty(_search))
                return;

            if (GUILayout.Button("✕", EditorStyles.toolbarButton, GUILayout.Width(ClearSearchButtonWidth)))
                _search = string.Empty;
        }

        private void DrawNodeRow(TreeNode node)
        {
            bool isSearching = !string.IsNullOrEmpty(_search);
            bool isSelfMatch = !isSearching
                || node.FullPath.IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0;
            bool hasMatchingChild = isSearching && HasMatchingChild(node);
            if (!isSelfMatch && !hasMatchingChild)
                return;

            bool isSelected = _selectedPath == node.FullPath;
            bool hasChildren = node.Children.Count > 0;
            Rect rowRect = EditorGUILayout.BeginHorizontal(GUILayout.Height(TreeRowHeight));
            if (isSelected)
                EditorGUI.DrawRect(rowRect, SelectionColor);

            GUILayout.Space(node.Depth * TreeIndentWidth);
            if (hasChildren)
                DrawExpandButton(node);
            else
                GUILayout.Space(ExpandButtonWidth + 2f);

            if (GUILayout.Button(new GUIContent(node.Name, node.FullPath), EditorStyles.label,
                GUILayout.Height(ExpandButtonHeight), GUILayout.ExpandWidth(true)))
            {
                _selectedPath = node.FullPath;
                _addParent = node.FullPath;
            }

            EditorGUILayout.EndHorizontal();
            _visibleRows++;
            if (!hasChildren || (!node.IsExpanded && !hasMatchingChild))
                return;

            foreach (TreeNode child in node.Children)
                DrawNodeRow(child);
        }

        private void DrawExpandButton(TreeNode node)
        {
            string arrow = node.IsExpanded ? "▼" : "▶";
            if (!GUILayout.Button(arrow, EditorStyles.label, GUILayout.Width(ExpandButtonWidth),
                GUILayout.Height(ExpandButtonHeight)))
            {
                return;
            }

            node.IsExpanded = !node.IsExpanded;
            if (node.IsExpanded)
                _collapsedPaths.Remove(node.FullPath);
            else
                _collapsedPaths.Add(node.FullPath);
        }

        private void DrawNodeInspector(TreeNode node)
        {
            RedDotPathEntry entry = _definition.Paths[node.Index];
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("节点详情", EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("取消", EditorStyles.miniButton, GUILayout.Width(50f)))
            {
                _selectedPath = null;
                _addParent = string.Empty;
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField(node.FullPath, EditorStyles.miniLabel);

            EditorGUI.BeginChangeCheck();
            string newName = EditorGUILayout.DelayedTextField("名称", node.Name);
            if (EditorGUI.EndChangeCheck() && !string.IsNullOrWhiteSpace(newName) && newName != node.Name)
                RenameSelectedNode(node, newName);

            EditorGUI.BeginChangeCheck();
            string newComment = EditorGUILayout.TextField("注释", entry.Comment);
            if (EditorGUI.EndChangeCheck() && newComment != entry.Comment)
            {
                Undo.RecordObject(_definition, "编辑注释");
                _definition.Paths[node.Index] = new RedDotPathEntry(entry.Path, newComment);
                MarkDirty();
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("删除", GUILayout.Width(50f)))
            {
                DeleteNode(node);
                GUIUtility.ExitGUI();
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawAddForm()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("添加到", GUILayout.Width(50f));
            string display = string.IsNullOrEmpty(_addParent) ? "根节点" : _addParent;
            if (EditorGUILayout.DropdownButton(new GUIContent(display), FocusType.Passive, GUILayout.ExpandWidth(true)))
                ShowParentMenu();

            EditorGUILayout.EndHorizontal();
            _addName = EditorGUILayout.TextArea(_addName, GUILayout.Height(AddFormNameHeight), GUILayout.ExpandWidth(true));
            _addComment = EditorGUILayout.TextField("注释", _addComment, GUILayout.ExpandWidth(true));
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("添加", GUILayout.Width(50f)))
                AddPaths();

            if (GUILayout.Button("清空", GUILayout.Width(50f)))
                ClearAddForm();

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        private void HandleSaveHotkey()
        {
            Event current = Event.current;
            bool isSave = current.type == EventType.KeyDown && (current.control || current.command)
                && current.keyCode == KeyCode.S;
            if (!isSave)
                return;

            SaveDefinition();
            current.Use();
        }

        private void SetDefinition(RedDotPathDefinition definition)
        {
            _definition = definition;
            _root = null;
            _selectedPath = null;
            _isDirty = false;
            _errorCount = 0;
            if (_definition == null)
            {
                EditorPrefs.DeleteKey(PathDefinitionGuidKey);
                return;
            }

            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(_definition));
            EditorPrefs.SetString(PathDefinitionGuidKey, guid);
            Toast($"已加载 {_definition.Paths.Count} 条路径");
        }

        private void SaveDefinition()
        {
            if (_definition == null || !_isDirty)
                return;

            EditorUtility.SetDirty(_definition);
            AssetDatabase.SaveAssets();
            _isDirty = false;
            Toast("已保存");
        }

        private void CreateDefinition()
        {
            string folder = EditorUtility.SaveFolderPanel("保存 RedDotPathDefinition", "Assets/", string.Empty);
            if (string.IsNullOrEmpty(folder))
                return;

            string relativeFolder = "Assets" + folder.Replace(Application.dataPath, string.Empty);
            string assetPath = Path.Combine(relativeFolder, "RedDotPathDefinition.asset");
            RedDotPathDefinition asset = CreateInstance<RedDotPathDefinition>();
            AssetDatabase.CreateAsset(asset, assetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            SetDefinition(asset);
            EditorGUIUtility.PingObject(asset);
            Toast("已创建");
        }

        private void AddPaths()
        {
            string text = _addName.Trim();
            if (string.IsNullOrEmpty(text))
            {
                Toast("请输入路径名称");
                return;
            }

            Undo.RecordObject(_definition, "添加路径");
            int added = 0;
            string firstNewPath = null;
            foreach (string line in text.Split('\n'))
            {
                string segment = line.Trim().Replace("/", "_").Replace(" ", "_").Replace("-", "_");
                if (string.IsNullOrEmpty(segment))
                    continue;

                string currentParent = _addParent;
                string[] parts = segment.Split('_');
                for (int partIndex = 0; partIndex < parts.Length; partIndex++)
                {
                    string part = parts[partIndex];
                    if (string.IsNullOrEmpty(part))
                        continue;

                    string fullPath = string.IsNullOrEmpty(currentParent) ? part : $"{currentParent}_{part}";
                    if (_definition.Paths.Any(entry => entry.Path == fullPath))
                    {
                        currentParent = fullPath;
                        continue;
                    }

                    string comment = partIndex == parts.Length - 1 ? _addComment.Trim() : string.Empty;
                    _definition.Paths.Add(new RedDotPathEntry(fullPath, comment));
                    currentParent = fullPath;
                    added++;
                    firstNewPath ??= fullPath;
                }
            }

            MarkDirty();
            _root = null;
            _addName = string.Empty;
            _addComment = string.Empty;
            Toast(added > 0 ? $"已添加 {added} 条路径" : "路径已全部存在");
            if (firstNewPath != null)
                _selectedPath = firstNewPath;
        }

        private void ClearAddForm()
        {
            _addName = string.Empty;
            _addComment = string.Empty;
            _addParent = string.Empty;
        }

        private void DeleteNode(TreeNode node)
        {
            if (node == null || node.Index < 0)
                return;

            HashSet<string> pathsToDelete = new HashSet<string>();
            CollectSubtree(node, pathsToDelete);
            string message = $"确认删除 \"{node.FullPath}\"？将删除 {pathsToDelete.Count} 条路径：\n"
                + string.Join("\n", pathsToDelete.OrderBy(path => path).Take(8));
            if (pathsToDelete.Count > 8)
                message += $"\n…还有 {pathsToDelete.Count - 8} 条";

            if (!EditorUtility.DisplayDialog("确认删除", message, "删除", "取消"))
                return;

            Undo.RecordObject(_definition, $"删除 {pathsToDelete.Count} 条路径");
            for (int index = _definition.Paths.Count - 1; index >= 0; index--)
            {
                if (pathsToDelete.Contains(_definition.Paths[index].Path))
                    _definition.Paths.RemoveAt(index);
            }

            MarkDirty();
            _selectedPath = null;
            _addParent = string.Empty;
            _root = null;
            Toast($"已删除 {pathsToDelete.Count} 条路径");
        }

        private void RenameSelectedNode(TreeNode node, string newName)
        {
            Undo.RecordObject(_definition, "重命名");
            if (!RenameNode(node, newName))
                return;

            _selectedPath = null;
            _addParent = string.Empty;
            _root = null;
            MarkDirty();
            Toast("已重命名为 " + newName);
        }

        private bool RenameNode(TreeNode node, string newName)
        {
            RedDotPathEntry oldEntry = _definition.Paths[node.Index];
            int separator = oldEntry.Path.LastIndexOf('_');
            string parentPath = separator >= 0 ? oldEntry.Path.Substring(0, separator) : string.Empty;
            string newPath = string.IsNullOrEmpty(parentPath) ? newName : $"{parentPath}_{newName}";
            if (_definition.Paths.Any(entry => entry.Path == newPath))
            {
                EditorUtility.DisplayDialog("错误", $"路径已存在：{newPath}", "确定");
                return false;
            }

            _definition.Paths[node.Index] = new RedDotPathEntry(newPath, oldEntry.Comment);
            string oldPrefix = oldEntry.Path + "_";
            string newPrefix = newPath + "_";
            for (int index = 0; index < _definition.Paths.Count; index++)
            {
                if (index == node.Index)
                    continue;

                RedDotPathEntry pathEntry = _definition.Paths[index];
                if (!pathEntry.Path.StartsWith(oldPrefix))
                    continue;

                string childPath = newPrefix + pathEntry.Path.Substring(oldPrefix.Length);
                _definition.Paths[index] = new RedDotPathEntry(childPath, pathEntry.Comment);
            }

            return true;
        }

        private void ShowParentMenu()
        {
            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent("根节点"), string.IsNullOrEmpty(_addParent), () => _addParent = string.Empty);
            menu.AddSeparator(string.Empty);
            foreach (RedDotPathEntry entry in _definition.Paths.OrderBy(item => DepthOf(item.Path))
                .ThenBy(item => item.Path))
            {
                string path = entry.Path;
                menu.AddItem(new GUIContent(path.Replace("_", " ▸ ")), _addParent == path, () => _addParent = path);
            }

            menu.ShowAsContext();
        }

        private void RebuildTree()
        {
            if (_root != null)
                return;

            _root = new TreeNode
            {
                Name = "Root",
                FullPath = string.Empty,
                Index = -1,
                Depth = -1,
                IsExpanded = true,
            };
            _nodeMap.Clear();
            _nodeMap[string.Empty] = _root;
            foreach (RedDotPathEntry entry in _definition.Paths.OrderBy(item => DepthOf(item.Path))
                .ThenBy(item => item.Path))
                InsertNode(entry.Path, _definition.Paths.IndexOf(entry));
        }

        private void InsertNode(string path, int index)
        {
            if (_nodeMap.ContainsKey(path))
                return;

            int separator = path.LastIndexOf('_');
            string parentPath = separator >= 0 ? path.Substring(0, separator) : string.Empty;
            if (!_nodeMap.ContainsKey(parentPath))
                InsertNode(parentPath, -1);

            TreeNode parent = _nodeMap[parentPath];
            TreeNode node = new TreeNode
            {
                Name = separator >= 0 ? path.Substring(separator + 1) : path,
                FullPath = path,
                Index = index,
                Depth = parent.Depth + 1,
                IsExpanded = !_collapsedPaths.Contains(path),
            };
            parent.Children.Add(node);
            _nodeMap[path] = node;
        }

        private void CollectSubtree(TreeNode node, HashSet<string> result)
        {
            if (node.Index >= 0)
                result.Add(node.FullPath);

            foreach (TreeNode child in node.Children)
                CollectSubtree(child, result);
        }

        private bool HasMatchingChild(TreeNode node)
        {
            foreach (TreeNode child in node.Children)
            {
                if (child.FullPath.IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0 || HasMatchingChild(child))
                    return true;
            }

            return false;
        }

        private static int DepthOf(string path)
        {
            return string.IsNullOrEmpty(path) ? 0 : path.Count(character => character == '_') + 1;
        }

        private void ValidatePaths()
        {
            if (_definition.Validate(out List<string> errors))
            {
                _errorCount = 0;
                EditorUtility.DisplayDialog("校验通过", $"全部 {_definition.Paths.Count} 条有效。", "确定");
                Toast("校验通过");
                return;
            }

            _errorCount = errors.Count;
            EditorUtility.DisplayDialog("校验发现问题", FormatErrors(errors), "确定");
            Toast($"校验发现 {errors.Count} 个问题");
        }

        private void GenerateAll()
        {
            _definition.NormalizePaths();
            _root = null;
            if (!ValidateForGeneration())
                return;

            MarkDirty();
            WriteGeneratedCode(GenerateConstantsCode, _definition.OutputPath);
            WriteGeneratedCode(GenerateRegistrationCode, _definition.RegistrationOutputPath);
            AssetDatabase.Refresh();
            Toast("代码生成完毕");
        }

        private bool ValidateForGeneration()
        {
            bool isValid = _definition.Validate(out List<string> errors);
            _errorCount = errors.Count;
            if (!isValid)
                EditorUtility.DisplayDialog("校验失败", FormatErrors(errors), "确定");

            return isValid;
        }

        private static void WriteGeneratedCode(Func<string> build, string relativePath)
        {
            string code = build();
            string fullPath = Path.Combine(Application.dataPath, relativePath);
            string directory = Path.GetDirectoryName(fullPath);
            if (!Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            File.WriteAllText(fullPath, code, new UTF8Encoding(true));
        }

        private static string FormatErrors(List<string> errors)
        {
            string message = string.Join("\n", errors.Take(MaxDialogErrorCount));
            if (errors.Count > MaxDialogErrorCount)
                message += $"\n…还有 {errors.Count - MaxDialogErrorCount} 条";

            return message;
        }

        private string GenerateConstantsCode()
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("// AUTO-GENERATED");
            builder.AppendLine($"// {DateTime.Now:yyyy-MM-dd HH:mm}");
            builder.AppendLine();
            if (!string.IsNullOrEmpty(_definition.Namespace))
            {
                builder.AppendLine($"namespace {_definition.Namespace}");
                builder.AppendLine("{");
            }

            builder.AppendLine($"    public static class {_definition.ClassName}");
            builder.AppendLine("    {");
            string lastParent = string.Empty;
            foreach (RedDotPathEntry entry in GetGenerationEntries())
            {
                int separator = entry.Path.LastIndexOf('_');
                string parent = separator >= 0 ? entry.Path.Substring(0, separator) : string.Empty;
                if (lastParent != parent && !string.IsNullOrEmpty(parent))
                    builder.AppendLine();

                lastParent = parent;
                string constantName = RedDotPathDefinition.GetConstantName(entry.Path);
                if (!string.IsNullOrEmpty(entry.Comment))
                    builder.AppendLine($"        /// <summary>{entry.Comment}</summary>");

                string literal = entry.Path.Replace("\\", "\\\\").Replace("\"", "\\\"");
                builder.AppendLine($"        public const string {constantName} = \"{literal}\";");
            }

            builder.AppendLine("    }");
            if (!string.IsNullOrEmpty(_definition.Namespace))
                builder.AppendLine("}");

            return builder.ToString();
        }

        private string GenerateRegistrationCode()
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("// AUTO-GENERATED");
            builder.AppendLine($"// {DateTime.Now:yyyy-MM-dd HH:mm}");
            builder.AppendLine();
            builder.AppendLine("using Game.Core;");
            builder.AppendLine();
            string className = _definition.ClassName;
            if (!string.IsNullOrEmpty(_definition.Namespace))
            {
                builder.AppendLine($"namespace {_definition.Namespace}");
                builder.AppendLine("{");
            }

            builder.AppendLine($"    public static class {className}Registration");
            builder.AppendLine("    {");
            builder.AppendLine("        public static void RegisterAll(RedDotCtrl ctrl)");
            builder.AppendLine("        {");
            foreach (RedDotPathEntry entry in GetGenerationEntries())
            {
                int separator = entry.Path.LastIndexOf('_');
                string parentConstant = separator >= 0
                    ? $"{className}.{RedDotPathDefinition.GetConstantName(entry.Path.Substring(0, separator))}" : "\"\"";
                string constantName = RedDotPathDefinition.GetConstantName(entry.Path);
                builder.AppendLine($"            ctrl.RegisterNode({className}.{constantName}, {parentConstant});");
            }

            builder.AppendLine("        }");
            builder.AppendLine("    }");
            if (!string.IsNullOrEmpty(_definition.Namespace))
                builder.AppendLine("}");

            return builder.ToString();
        }

        private IEnumerable<RedDotPathEntry> GetGenerationEntries()
        {
            return _definition.Paths.Select(entry => new RedDotPathEntry(
                    RedDotPathDefinition.NormalizePath(entry.Path), entry.Comment))
                .OrderBy(entry => DepthOf(entry.Path)).ThenBy(entry => entry.Path, StringComparer.Ordinal);
        }

        private void Toast(string message)
        {
            _status = message;
            _statusUntil = EditorApplication.timeSinceStartup + StatusDurationSeconds;
            Repaint();
        }

        private string CurrentStatus()
        {
            if (!string.IsNullOrEmpty(_status) && EditorApplication.timeSinceStartup <= _statusUntil)
                return _status;

            return "就绪";
        }

        private void MarkDirty()
        {
            _isDirty = true;
            EditorUtility.SetDirty(_definition);
        }

        private sealed class TreeNode
        {
            public string Name;
            public string FullPath;
            public int Index = -1;
            public List<TreeNode> Children = new();
            public bool IsExpanded = true;
            public int Depth;
        }
    }
}
