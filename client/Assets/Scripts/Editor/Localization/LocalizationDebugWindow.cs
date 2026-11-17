using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Game.Editor.Common;
using Game.Editor.Luban;
using Luban.SimpleJSON;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Localization
{
    public sealed class LocalizationDebugWindow : GameEditorWindow
    {
        const string MenuPath = "游戏框架/Localization/本地化调试";
        const string WindowTitle = "本地化调试";
        const float RefreshButtonWidth = 50f;

        private static readonly GameLanguage[] Languages = GameLanguageExtensions.GetSupportedLanguages().ToArray();
        private static readonly string[] LanguageNames = Languages
            .Select(language => $"{language.GetDisplayName()} ({language.ToLanguageCode()})").ToArray();

        readonly List<string> _keys = new();
        readonly Dictionary<string, LocalizationRowSnapshot> _rowsByKey = new();

        Vector2 _listScroll;
        int _selectedIndex = -1;
        GameLanguage _previewLanguage = GameLanguage.ZhCN;
        string _scanResult = string.Empty;

        protected override bool HasLeftPane => true;

        [MenuItem(MenuPath, false, 40)]
        public static void Open()
        {
            var window = GetWindow<LocalizationDebugWindow>();
            window.titleContent = new GUIContent(WindowTitle);
            window.minSize = window.MinWindowSize;
            window.ReloadTableData();
        }

        protected override void DrawToolbar()
        {
            EditorToolbar.Draw(() =>
                {
                    if (EditorToolbar.Button("刷新", RefreshButtonWidth))
                        ReloadTableData();
                },
                () =>
                {
                    if (Application.isPlaying && LocalizationManager.Instance != null)
                    {
                        GameLanguage newLanguage = DrawLanguagePopup(LocalizationManager.Instance.CurrentLanguage);
                        if (newLanguage != LocalizationManager.Instance.CurrentLanguage)
                            LocalizationManager.Instance.SetLanguage(newLanguage);
                    }
                    else
                    {
                        _previewLanguage = DrawLanguagePopup(_previewLanguage);
                    }
                });
        }

        private static GameLanguage DrawLanguagePopup(GameLanguage language)
        {
            int selectedIndex = Array.IndexOf(Languages, language);
            int newIndex = EditorGUILayout.Popup(selectedIndex, LanguageNames, GUILayout.Width(170f));
            return Languages[newIndex];
        }

        protected override void DrawLeftPane()
        {
            _listScroll = EditorGUILayout.BeginScrollView(_listScroll, GUILayout.ExpandHeight(true));
            for (int i = 0; i < _keys.Count; i++)
            {
                string key = _keys[i];
                string label = _rowsByKey.TryGetValue(key, out LocalizationRowSnapshot row) && row.ExportCode
                    ? $"* {key}"
                    : key;
                if (GUILayout.Toggle(_selectedIndex == i, label, EditorStyles.toolbarButton))
                    _selectedIndex = i;
            }

            EditorGUILayout.EndScrollView();
        }

        protected override void DrawContent()
        {
            if (_selectedIndex < 0 || _selectedIndex >= _keys.Count)
            {
                EditorGUILayout.HelpBox("选择左侧 Key 查看详情。", MessageType.Info);
                DrawScanSection();
                return;
            }

            string key = _keys[_selectedIndex];
            if (!_rowsByKey.TryGetValue(key, out LocalizationRowSnapshot row))
            {
                DrawScanSection();
                return;
            }

            EditorGUILayout.LabelField("Key", string.IsNullOrEmpty(row.Key) ? "(空)" : row.Key);
            EditorGUILayout.LabelField("Desc", row.Desc);
            EditorGUILayout.LabelField("Export Code", row.ExportCode.ToString());
            EditorGUILayout.LabelField("ZhCn", row.ZhCn);
            EditorGUILayout.LabelField("ZhTw", row.ZhTw);
            EditorGUILayout.LabelField("En", row.En);
            EditorGUILayout.LabelField("Ko", row.Ko);

            if (Application.isPlaying && LocalizationManager.Instance != null)
            {
                EditorGUILayout.Space(8f);
                EditorGUILayout.LabelField("Runtime", LocalizationManager.Instance.Get(key));
            }

            DrawScanSection();
        }

        void DrawScanSection()
        {
            EditorGUILayout.Space(12f);
            if (GUILayout.Button("扫描 LocalizeText 缺失 Key"))
                ScanMissingKeys();

            if (!string.IsNullOrEmpty(_scanResult))
                EditorGUILayout.HelpBox(_scanResult, MessageType.None);
        }

        void ReloadTableData()
        {
            _keys.Clear();
            _rowsByKey.Clear();
            _selectedIndex = -1;

            LocalizationKeyCatalog.InvalidateCache();

            string jsonPath = Path.Combine(LubanPathSettings.OutputDataDir, "tblocalization.json");
            if (!File.Exists(jsonPath))
            {
                Repaint();
                return;
            }

            JSONNode root = JSON.Parse(File.ReadAllText(jsonPath));
            if (root == null || !root.IsArray)
            {
                Repaint();
                return;
            }

            foreach (JSONNode rowNode in root.Children)
            {
                string key = rowNode["Key"];
                if (string.IsNullOrEmpty(key))
                    continue;

                var row = new LocalizationRowSnapshot
                {
                    Key = rowNode["Key"],
                    Desc = rowNode["Desc"],
                    ZhCn = rowNode["ZhCn"],
                    ZhTw = rowNode["ZhTw"],
                    En = rowNode["En"],
                    Ko = rowNode["Ko"],
                    ExportCode = rowNode["ExportCode"].AsBool,
                };
                _rowsByKey[key] = row;
                _keys.Add(key);
            }

            _keys.Sort(StringComparer.Ordinal);
            Repaint();
        }

        private void ScanMissingKeys()
        {
            ReloadTableData();
            var keys = new HashSet<string>(_rowsByKey.Keys, StringComparer.Ordinal);
            var missing = new List<string>();
            string[] guids = AssetDatabase.FindAssets("t:Prefab");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                    continue;

                LocalizeText[] components = prefab.GetComponentsInChildren<LocalizeText>(true);
                for (int j = 0; j < components.Length; j++)
                {
                    string key = components[j].Key;
                    if (!string.IsNullOrEmpty(key) && !keys.Contains(key) && !missing.Contains(key))
                        missing.Add(key);
                }
            }

            _scanResult = missing.Count == 0
                ? "未发现缺失 Key。"
                : $"缺失 Key ({missing.Count}):\n" + string.Join("\n", missing);
        }

        sealed class LocalizationRowSnapshot
        {
            public string Key;
            public string Desc;
            public string ZhCn;
            public string ZhTw;
            public string En;
            public string Ko;
            public bool ExportCode;
        }
    }
}
