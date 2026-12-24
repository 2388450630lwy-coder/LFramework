using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Game.Core.UI.View;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Editor.UI.Gui
{
    [CustomEditor(typeof(GUIBinding))]
    internal sealed class GUIBindingEditor : UnityEditor.Editor
    {
        private const string PendingValidationKey = "GUIBindingEditor.PendingValidation";
        private string _message;
        private MessageType _messageType;
        private readonly List<Component> _components = new();

        public override void OnInspectorGUI()
        {
            var binding = (GUIBinding)target;
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty(nameof(GUIBinding.GuiClass)), new GUIContent("GUI 类"));
            ApplyChanges();

            try
            {
                DrawEntries(binding);
                using (new EditorGUI.DisabledScope(EditorApplication.isCompiling))
                {
                    if (GUILayout.Button("生成绑定"))
                    {
                        if (GuiIndexBindingGenerator.Generate(binding))
                        {
                            SessionState.SetString(PendingValidationKey, EntityId.ToULong(binding.GetEntityId()).ToString());
                            ShowMessage($"已更新 {binding.GuiClass}.cs，编译完成后将自动校验。");
                        }
                        else
                        {
                            ShowMessage(Validate(binding));
                        }
                    }
                }
            }
            catch (BuildFailedException exception)
            {
                ShowMessage(exception.Message, MessageType.Error);
            }

            if (!string.IsNullOrEmpty(_message))
                EditorGUILayout.HelpBox(_message, _messageType);
        }

        private void DrawEntries(GUIBinding binding)
        {
            SerializedProperty entries = serializedObject.FindProperty(nameof(GUIBinding.Entries));
            if (GUILayout.Button("+ 添加组件"))
            {
                entries.InsertArrayElementAtIndex(0);
                SerializedProperty added = entries.GetArrayElementAtIndex(0);
                added.FindPropertyRelative(nameof(GUIBinding.Entry.FieldName)).stringValue = string.Empty;
                added.FindPropertyRelative(nameof(GUIBinding.Entry.Target)).objectReferenceValue = null;
                added.isExpanded = true;
                ApplyChanges();
                GUIUtility.ExitGUI();
            }

            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty row = entries.GetArrayElementAtIndex(i);
                SerializedProperty name = row.FindPropertyRelative(nameof(GUIBinding.Entry.FieldName));
                SerializedProperty reference = row.FindPropertyRelative(nameof(GUIBinding.Entry.Target));
                using var box = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
                using (new EditorGUILayout.HorizontalScope())
                {
                    string title = string.IsNullOrEmpty(name.stringValue) ? "新绑定" : name.stringValue;
                    using (new EditorGUI.IndentLevelScope())
                        row.isExpanded = EditorGUILayout.Foldout(row.isExpanded, title, true);
                    if (GUILayout.Button("移除", EditorStyles.miniButton, GUILayout.Width(42f)))
                    {
                        entries.DeleteArrayElementAtIndex(i);
                        ApplyChanges();
                        GUIUtility.ExitGUI();
                    }
                }

                if (row.isExpanded)
                    DrawEntry(binding, row, name, reference);
                else
                {
                    using (new EditorGUI.DisabledScope(true))
                        EditorGUILayout.ObjectField(reference.objectReferenceValue, typeof(Object), true);
                }
            }

            ApplyChanges();
        }

        private void DrawEntry(GUIBinding binding, SerializedProperty row, SerializedProperty name, SerializedProperty reference)
        {
            GameObject node = GetNode(reference.objectReferenceValue);
            EditorGUI.BeginChangeCheck();
            var selected = (GameObject)EditorGUILayout.ObjectField(node, typeof(GameObject), true);
            if (EditorGUI.EndChangeCheck())
            {
                SetTarget(binding, row, selected);
                node = GetNode(reference.objectReferenceValue);
            }

            if (node == null)
            {
                EditorGUILayout.HelpBox("拖入节点后，从下拉列表选择组件。", MessageType.Info);
                return;
            }

            node.GetComponents(_components);
            _components.RemoveAll(item => item == null || item is GUIBinding);
            var labels = new string[_components.Count + 1];
            labels[0] = "GameObject";
            for (int i = 0; i < _components.Count; i++)
            {
                Component component = _components[i];
                string label = component.GetType().Name;
                int ordinal = 1;
                for (int j = 0; j < i; j++)
                {
                    if (_components[j].GetType() == component.GetType())
                        ordinal++;
                }
                labels[i + 1] = ordinal == 1 ? label : $"{label} ({ordinal})";
            }

            int current = _components.IndexOf(reference.objectReferenceValue as Component) + 1;
            int next = EditorGUILayout.Popup(current, labels);
            if (current != next)
                SetTarget(binding, row, next == 0 ? node : _components[next - 1]);

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("名称", GUILayout.Width(32f));
                name.stringValue = EditorGUILayout.TextField(name.stringValue);
            }
        }

        private void SetTarget(GUIBinding binding, SerializedProperty row, Object item)
        {
            GameObject node = GetNode(item);
            if (node != null && !node.transform.IsChildOf(binding.transform))
            {
                ShowMessage("请从当前 GUI 层级内选择节点。", MessageType.Error);
                return;
            }

            var reference = row.FindPropertyRelative(nameof(GUIBinding.Entry.Target));
            var name = row.FindPropertyRelative(nameof(GUIBinding.Entry.FieldName));
            bool isAutomatic = string.IsNullOrEmpty(name.stringValue) || name.stringValue == SuggestName(reference.objectReferenceValue);
            if (item != null && isAutomatic)
                name.stringValue = SuggestName(item);

            reference.objectReferenceValue = item;
        }

        private static GameObject GetNode(Object item)
        {
            return item is Component component ? component.gameObject : item as GameObject;
        }

        private static string SuggestName(Object item)
        {
            if (item == null)
                return string.Empty;

            string suffix = item.name.Substring(item.name.LastIndexOf(']') + 1);
            suffix = Regex.Replace(suffix, @"[^\p{L}\p{Nd}_]", "");
            string typeName = item.GetType().Name;
            string prefix = typeName.ToLowerInvariant() switch
            {
                "button" => "Btn",
                "toggle" => "Toggle",
                "image" => "Img",
                "input" => "Input",
                "text" => "Txt",
                "tmp" => "Tmp",
                "transform" => "Trans",
                "gameobject" => "Obj",
                _ => typeName
            };
            return prefix + suffix;
        }

        private void ApplyChanges()
        {
            if (serializedObject.ApplyModifiedProperties())
                _message = null;
        }

        [UnityEditor.Callbacks.DidReloadScripts]
        private static void OnScriptsReloaded()
        {
            string pending = SessionState.GetString(PendingValidationKey, string.Empty);
            if (!ulong.TryParse(pending, out ulong id))
                return;

            SessionState.EraseString(PendingValidationKey);
            EditorApplication.delayCall += () => ValidateAfterReload(EntityId.FromULong(id));
        }

        private static void ValidateAfterReload(EntityId id)
        {
            if (EditorUtility.EntityIdToObject(id) is not GUIBinding binding)
            {
                Debug.LogWarning("[GUIBinding] 校验对象已关闭，请重新打开预制体并点击「生成绑定并校验」。");
                return;
            }

            string message;
            MessageType type = MessageType.Info;
            try
            {
                GuiIndexBindingGenerator.Validate(binding);
                message = Validate(binding);
                Debug.Log($"[GUIBinding] {binding.GuiClass} {message}", binding);
            }
            catch (BuildFailedException exception)
            {
                message = exception.Message;
                type = MessageType.Error;
                Debug.LogError($"[GUIBinding] {message}", binding);
            }

            foreach (var editor in Resources.FindObjectsOfTypeAll<GUIBindingEditor>())
            {
                if (editor.target != binding)
                    continue;

                editor.ShowMessage(message, type);
                editor.Repaint();
            }
        }

        private static string Validate(GUIBinding binding)
        {
            Type type = GuiIndexBindingGenerator.GetGuiType(binding);
            var gui = (BaseGUI)Activator.CreateInstance(type);
            gui.Bind(binding.transform);
            if (gui.Main != binding.transform.Find("Main"))
                throw new BuildFailedException($"{type.Name}.Main 与预制体不一致。");

            foreach (GUIBinding.Entry entry in binding.Entries)
            {
                FieldInfo field = type.GetField(entry.FieldName);
                if (field == null || (Object)field.GetValue(gui) != entry.Target)
                    throw new BuildFailedException($"{type.Name}.{entry.FieldName} 与预制体引用不一致。");
            }

            return $"Main 和 {binding.Entries.Count} 个绑定校验通过。";
        }

        private void ShowMessage(string message, MessageType type = MessageType.Info)
        {
            _message = message;
            _messageType = type;
        }
    }
}
