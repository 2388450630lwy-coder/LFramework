using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Debugger
{
    public class HierarchyWindow : DebuggerWindowBase
    {
        // ── 状态 ─────────────────────────────────────────────────────────
        private Vector2 _treeScrollPos   = Vector2.zero;
        private Vector2 _detailScrollPos = Vector2.zero;

        private GameObject _selectedGo       = null;
        private Component[] _cachedComponents = null;

        private readonly HashSet<EntityId> _expandedIds = new HashSet<EntityId>();
        private string _searchText   = string.Empty;
        private bool   _showInactive = true;

        // 缓存根节点，在 Enter / Refresh 时更新，避免每帧 GetRootGameObjects() 分配
        private readonly List<(string sceneName, GameObject[] roots)> _sceneRoots =
            new List<(string, GameObject[])>();

        private bool _needRefresh = true;

        // DontDestroyOnLoad 场景缓存（运行时只需获取一次）
        private Scene _ddolScene;
        private bool  _ddolSceneFetched = false;

        // 分节折叠：_sceneRoots 的索引在集合内表示该节已折叠（不展开时仍显示节标题行）
        private readonly HashSet<int> _foldedSectionIndices = new HashSet<int>();

        // ── 生命周期 ──────────────────────────────────────────────────────
        protected override void OnEnter()
        {
            base.OnEnter();
            _needRefresh = true;
        }

        protected override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            if (_needRefresh)
            {
                RefreshSceneRoots();
                _needRefresh = false;
            }

            // 选中对象被销毁时自动清空
            if (_selectedGo == null && _cachedComponents != null)
                _cachedComponents = null;
        }

        // ── 主绘制 ────────────────────────────────────────────────────────
        protected override void OnDrawScrollableWindow()
        {
            DrawToolbar();

            GUILayout.BeginHorizontal();
            {
                // 左侧：场景树（固定宽度）
                GUILayout.BeginVertical("box", GUILayout.Width(200f));
                _treeScrollPos = GUILayout.BeginScrollView(_treeScrollPos);
                {
                    DrawSceneTree();
                }
                GUILayout.EndScrollView();
                GUILayout.EndVertical();

                // 右侧：详情面板（撑满剩余宽度）
                GUILayout.BeginVertical("box", GUILayout.ExpandWidth(true));
                DrawDetailPanel();
                GUILayout.EndVertical();
            }
            GUILayout.EndHorizontal();
        }

        // ── 工具栏 ────────────────────────────────────────────────────────
        private void DrawToolbar()
        {
            GUILayout.BeginHorizontal();

            GUILayout.Label("<b>Hierarchy</b>", GUILayout.Width(80f));

            string newSearch = GUILayout.TextField(_searchText, GUILayout.ExpandWidth(true));
            if (newSearch != _searchText)
            {
                _searchText = newSearch;
                if (!string.IsNullOrEmpty(_searchText))
                    ExpandMatchingNodes();
            }

            if (GUILayout.Button("✕", GUILayout.Width(28f)))
                _searchText = string.Empty;

            bool newShowInactive = GUILayout.Toggle(_showInactive, "Inactive", GUILayout.Width(70f));
            if (newShowInactive != _showInactive)
                _showInactive = newShowInactive;

            if (GUILayout.Button("Refresh", GUILayout.Width(65f)))
                _needRefresh = true;

            GUILayout.EndHorizontal();
        }

        // ── 场景树 ────────────────────────────────────────────────────────
        private void DrawSceneTree()
        {
            for (int si = 0; si < _sceneRoots.Count; si++)
            {
                (string sceneName, GameObject[] roots) = _sceneRoots[si];
                bool sectionExpanded = !_foldedSectionIndices.Contains(si);

                GUILayout.BeginHorizontal();
                {
                    if (GUILayout.Button(sectionExpanded ? "▼" : "►",
                        GUILayout.Width(22f), GUILayout.Height(20f)))
                    {
                        if (sectionExpanded) _foldedSectionIndices.Add(si);
                        else                  _foldedSectionIndices.Remove(si);
                    }
                    GUILayout.Label(
                        $"<b><color=#aaddff>[{sceneName}]</color></b><color=#888888> ({roots.Length})</color>",
                        GUILayout.ExpandWidth(true));
                }
                GUILayout.EndHorizontal();

                if (sectionExpanded)
                {
                    foreach (GameObject root in roots)
                        DrawNode(root, 0);
                }
            }
        }

        private void DrawNode(GameObject go, int depth)
        {
            if (!_showInactive && !go.activeInHierarchy) return;

            bool hasChildren = go.transform.childCount > 0;
            EntityId entityId = go.GetEntityId();
            bool isExpanded = _expandedIds.Contains(entityId);

            // 搜索过滤：自身不匹配且后代不匹配则跳过
            bool selfMatch = MatchSearch(go.name);
            bool descMatch = !selfMatch && HasMatchingDescendant(go);
            if (!string.IsNullOrEmpty(_searchText) && !selfMatch && !descMatch) return;

            GUILayout.BeginHorizontal();
            GUILayout.Space(depth * 14f);

            // 展开/折叠按钮
            if (hasChildren)
            {
                if (GUILayout.Button(isExpanded ? "▼" : "►",
                    GUILayout.Width(22f), GUILayout.Height(20f)))
                {
                    if (isExpanded)
                        _expandedIds.Remove(entityId);
                    else
                        _expandedIds.Add(entityId);
                }
            }
            else
            {
                GUILayout.Space(26f);
            }

            // 节点名称（非激活变灰）
            string label = go.activeSelf
                ? go.name
                : $"<color=#666666>{go.name}</color>";

            bool isSelected = (_selectedGo == go);
            if (GUILayout.Toggle(isSelected, label, GUILayout.ExpandWidth(true)) && !isSelected)
            {
                _selectedGo       = go;
                _cachedComponents = go.GetComponents<Component>();
            }

            GUILayout.EndHorizontal();

            // 递归子节点（有搜索时忽略展开状态，显示完整匹配路径）
            if (hasChildren && (isExpanded || descMatch))
            {
                for (int i = 0; i < go.transform.childCount; i++)
                    DrawNode(go.transform.GetChild(i).gameObject, depth + 1);
            }
        }

        // ── 详情面板 ──────────────────────────────────────────────────────
        private void DrawDetailPanel()
        {
            if (_selectedGo == null)
            {
                GUILayout.FlexibleSpace();
                GUILayout.Label(
                    "<color=#666666><i>Select a GameObject\nto view details.</i></color>",
                    GUILayout.ExpandWidth(true));
                GUILayout.FlexibleSpace();
                return;
            }

            GUILayout.Label($"<b>{_selectedGo.name}</b>");

            _detailScrollPos = GUILayout.BeginScrollView(_detailScrollPos, GUILayout.ExpandHeight(true));
            {
                // 基础属性
                DrawItem("Tag",    _selectedGo.tag);
                DrawItem("Layer",  LayerMask.LayerToName(_selectedGo.layer));
                DrawItem("Active", $"{_selectedGo.activeSelf} / {_selectedGo.activeInHierarchy}");
                DrawItem("Static", _selectedGo.isStatic.ToString());
                DrawItem("Scene",  _selectedGo.scene.name);

                // Transform / RectTransform（UGUI 使用后者）
                GUILayout.Space(4f);
                Transform t = _selectedGo.transform;
                if (t is RectTransform rt)
                {
                    GUILayout.Label("<b>RectTransform (UI)</b>");
                    DrawItem("Anchored Position",   rt.anchoredPosition.ToString("F1"));
                    DrawItem("Anchored Position3D", rt.anchoredPosition3D.ToString("F1"));
                    DrawItem("Size Delta",          rt.sizeDelta.ToString("F1"));
                    DrawItem("Rect (px)",         $"{rt.rect.width:F0}×{rt.rect.height:F0} @ ({rt.rect.x:F0},{rt.rect.y:F0})");
                    DrawItem("Anchor Min",        rt.anchorMin.ToString("F2"));
                    DrawItem("Anchor Max",        rt.anchorMax.ToString("F2"));
                    DrawItem("Pivot",             rt.pivot.ToString("F2"));
                    DrawItem("Offset Min",        rt.offsetMin.ToString("F1"));
                    DrawItem("Offset Max",        rt.offsetMax.ToString("F1"));
                    DrawItem("Local Position",    rt.localPosition.ToString("F1"));
                    DrawItem("Local Scale",       rt.localScale.ToString("F2"));
                    DrawItem("World Position",    rt.position.ToString("F1"));
                    DrawItem("Local Rotation",    rt.localEulerAngles.ToString("F0"));
                    DrawItem("Parent",            rt.parent != null ? rt.parent.name : "<none>");
                    DrawItem("Children",          rt.childCount.ToString());
                }
                else
                {
                    GUILayout.Label("<b>Transform</b>");
                    DrawItem("Position",  t.position.ToString("F2"));
                    DrawItem("Rotation",  t.eulerAngles.ToString("F1"));
                    DrawItem("Scale",     t.localScale.ToString("F2"));
                    DrawItem("Children",  t.childCount.ToString());
                }

                // 组件列表
                GUILayout.Space(4f);
                GUILayout.Label("<b>Components</b>");
                if (_cachedComponents != null)
                {
                    foreach (Component comp in _cachedComponents)
                    {
                        if (comp == null) continue;
                        string typeName  = comp.GetType().Name;
                        string ns        = comp.GetType().Namespace;
                        string fullLabel = string.IsNullOrEmpty(ns)
                            ? $"  • {typeName}"
                            : $"  • {typeName}\n    <color=#888888><size=9>{ns}</size></color>";

                        if (GUILayout.Button(fullLabel, "label"))
                            DebuggerClipboard.Copy(comp.GetType().FullName);
                    }
                }
            }
            GUILayout.EndScrollView();

            // 操作按钮固定在底部
            GUILayout.Space(4f);
            string toggleLabel = _selectedGo.activeSelf ? "Deactivate" : "Activate";
            if (GUILayout.Button(toggleLabel, GUILayout.Height(26f)))
                _selectedGo.SetActive(!_selectedGo.activeSelf);

            if (GUILayout.Button("Destroy", GUILayout.Height(26f)))
            {
                UnityEngine.Object.Destroy(_selectedGo);
                _selectedGo       = null;
                _cachedComponents = null;
                _needRefresh      = true;
            }
        }

        // ── 工具方法 ──────────────────────────────────────────────────────
        private void RefreshSceneRoots()
        {
            // 编辑态下禁止调用 DontDestroyOnLoad，且 DDOL 场景只存在于运行中
            if (!Application.isPlaying)
            {
                _ddolSceneFetched = false; // 下次进 Play 重新解析 DDOL 场景引用
            }

            _sceneRoots.Clear();

            // 普通场景
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                _sceneRoots.Add((scene.name, scene.GetRootGameObjects()));
            }

            // DontDestroyOnLoad 场景（仅运行时可探测；编辑器下 DontDestroyOnLoad 非法）
            if (Application.isPlaying)
            {
                Scene ddol = GetDontDestroyOnLoadScene();
                if (ddol.IsValid())
                {
                    GameObject[] ddolRoots = ddol.GetRootGameObjects();
                    if (ddolRoots.Length > 0)
                        _sceneRoots.Add(("DontDestroyOnLoad", ddolRoots));
                }
            }
        }

        /// <summary>
        /// 通过临时对象获取 DontDestroyOnLoad 场景引用（每运行期缓存一次）。
        /// 非 Play 模式禁止调用 <see cref="Object.DontDestroyOnLoad"/>。
        /// </summary>
        private Scene GetDontDestroyOnLoadScene()
        {
            if (!Application.isPlaying)
                return default(Scene);

            if (!_ddolSceneFetched)
            {
                GameObject probe = new GameObject("[DDOL_Probe]");
                UnityEngine.Object.DontDestroyOnLoad(probe);
                _ddolScene = probe.scene;
                UnityEngine.Object.DestroyImmediate(probe);
                _ddolSceneFetched = true;
            }
            return _ddolScene;
        }

        private bool MatchSearch(string name)
        {
            return string.IsNullOrEmpty(_searchText) ||
                   name.IndexOf(_searchText, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private bool HasMatchingDescendant(GameObject go)
        {
            for (int i = 0; i < go.transform.childCount; i++)
            {
                GameObject child = go.transform.GetChild(i).gameObject;
                if (MatchSearch(child.name)) return true;
                if (HasMatchingDescendant(child)) return true;
            }
            return false;
        }

        /// <summary>搜索时自动展开所有含匹配后代的节点，并展开有结果的分节。</summary>
        private void ExpandMatchingNodes()
        {
            _expandedIds.Clear();
            for (int si = 0; si < _sceneRoots.Count; si++)
            {
                bool anyMatch = false;
                foreach (GameObject root in _sceneRoots[si].roots)
                {
                    if (ExpandIfContainsMatch(root))
                        anyMatch = true;
                }
                if (anyMatch)
                    _foldedSectionIndices.Remove(si);
            }
        }

        private bool ExpandIfContainsMatch(GameObject go)
        {
            bool childHit = false;
            for (int i = 0; i < go.transform.childCount; i++)
                childHit |= ExpandIfContainsMatch(go.transform.GetChild(i).gameObject);

            if (childHit || MatchSearch(go.name))
            {
                _expandedIds.Add(go.GetEntityId());
                return true;
            }
            return false;
        }
    }
}
