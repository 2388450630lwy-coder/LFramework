using System.Collections.Generic;
using Coffee.UIExtensions;
using UnityEditor;
using UnityEngine;

namespace UIComponents.UIAnim.Editor
{
    public partial class UIAnimationCommonTriggerEditor
    {
        private const float InitLabelWidth = 76f;
        private const float BeginEndToolbarWidth = 116f;
        private const float TransportButtonWidth = 40f;
        private const float IconButtonWidth = 22f;
        private const float NestedDeleteSize = 18f;
        private const float ButtonGap = 4f;
        private const float SectionSpacing = 2f;
        private const float PreferredPreviewWidth = 56f;
        private const float MinPopupWidth = 72f;
        private const float NarrowPopupWidth = 48f;
        private const float MinFoldoutWidth = 48f;
        private const float FoldoutArrowInset = 14f;
        private const float InitButtonWidth = 52f;
        private const float LabelWidthCap = 72f;
        private const float LabelWidthRatio = 0.28f;
        private const float LabelGap = 8f;
        private const float MinButtonScale = 0.65f;

        private static readonly GUIContent ForceTargetLabel = new GUIContent("强制 UIAnim 目标为本 Trigger");
        private static readonly Color PreviewButtonColor = new Color(0.35f, 0.95f, 0.35f);

        private SerializedProperty _forceUiAnimTargetSelfProp;
        private SerializedProperty _initStateItemListProp;
        private SerializedProperty _triggerListProp;

        private readonly Dictionary<string, bool> _nestedListExpanded = new Dictionary<string, bool>();

        private bool _isInitSectionExpanded = true;
        private bool _isTriggerSectionExpanded = true;

        private void CacheInspectorProperties()
        {
            _forceUiAnimTargetSelfProp = serializedObject.FindProperty(nameof(UIAnimationCommonTrigger.ForceUIAnimTargetSelf));
            _initStateItemListProp = serializedObject.FindProperty(nameof(UIAnimationCommonTrigger.InitStateItemList));
            _triggerListProp = serializedObject.FindProperty(nameof(UIAnimationCommonTrigger.TriggerList));
        }

        private void ClearInspectorListCache()
        {
            _nestedListExpanded.Clear();
        }

        private void DrawCustomInspector()
        {
            if (Event.current == null)
                return;

            if (_commonTrigger == null)
            {
                EditorGUILayout.HelpBox("无效的 UIAnimationCommonTrigger 目标。", MessageType.Error);
                return;
            }

            EnsureSerializedProperties();
            if (_forceUiAnimTargetSelfProp == null)
                return;

            EditorGUILayout.PropertyField(_forceUiAnimTargetSelfProp, ForceTargetLabel);
            EditorGUILayout.Space(ButtonGap);
            DrawInitStateSection();
            EditorGUILayout.Space(SectionSpacing);
            DrawTriggerListSection();
        }

        private void EnsureSerializedProperties()
        {
            if (_forceUiAnimTargetSelfProp == null
                || _initStateItemListProp == null
                || _triggerListProp == null)
            {
                CacheInspectorProperties();
            }
        }

        private void DrawInitStateSection()
        {
            if (_initStateItemListProp == null)
                return;

            DrawSectionHeader(ref _isInitSectionExpanded, "初始状态",
                () => _initStateItemListProp.InsertArrayElementAtIndex(_initStateItemListProp.arraySize),
                shouldShowInitButton: true);

            if (!_isInitSectionExpanded)
                return;

            for (int i = 0; i < _initStateItemListProp.arraySize; i++)
                DrawInitStateItem(i);
        }

        private void DrawInitStateItem(int index)
        {
            var itemProp = _initStateItemListProp.GetArrayElementAtIndex(index);
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            EditorGUILayout.LabelField("初始动画组", GUILayout.Width(InitLabelWidth));
            EditorGUILayout.PropertyField(
                itemProp.FindPropertyRelative(nameof(UIAnimationCommonTrigger.InitStateSetterItem.uiTotalCommander)),
                GUIContent.none);

            var beginEndProp = itemProp.FindPropertyRelative(nameof(UIAnimationCommonTrigger.InitStateSetterItem.BeginOrEndEnum));
            EditorGUI.BeginChangeCheck();
            beginEndProp.intValue = GUILayout.Toolbar(beginEndProp.intValue, new[] { "Begin", "End" },
                GUILayout.Width(BeginEndToolbarWidth));
            if (EditorGUI.EndChangeCheck()
                && _commonTrigger.InitStateItemList != null
                && index < _commonTrigger.InitStateItemList.Count
                && _commonTrigger.InitStateItemList[index] != null)
            {
                _commonTrigger.InitStateItemList[index].BeginEndChanged();
            }

            if (GUILayout.Button("×", GUILayout.Width(IconButtonWidth)))
                _initStateItemListProp.DeleteArrayElementAtIndex(index);

            EditorGUILayout.EndHorizontal();
        }

        private void DrawTriggerListSection()
        {
            if (_triggerListProp == null)
                return;

            DrawSectionHeader(ref _isTriggerSectionExpanded, "动画组",
                () => _triggerListProp.InsertArrayElementAtIndex(_triggerListProp.arraySize),
                shouldShowInitButton: false);

            if (!_isTriggerSectionExpanded)
                return;

            for (int i = 0; i < _triggerListProp.arraySize; i++)
                DrawTriggerBox(i);
        }

        private void DrawSectionHeader(ref bool expanded, string title, System.Action onAdd, bool shouldShowInitButton)
        {
            float line = EditorGUIUtility.singleLineHeight;
            var row = GUILayoutUtility.GetRect(0f, line, GUILayout.ExpandWidth(true));
            // Foldout 箭头画在矩形左侧，向右收进箭头宽度，避免超出父级左边界。
            row.xMin += Mathf.Max(FoldoutArrowInset, EditorStyles.foldout.padding.left);

            var addRect = new Rect(row.xMax - IconButtonWidth, row.y, IconButtonWidth, line);
            Rect initRect = default;
            float foldoutRight = addRect.x - ButtonGap;
            if (shouldShowInitButton)
            {
                initRect = new Rect(addRect.x - InitButtonWidth - ButtonGap, row.y, InitButtonWidth, line);
                foldoutRight = initRect.x - ButtonGap;
            }

            var foldoutRect = new Rect(row.x, row.y, Mathf.Max(MinFoldoutWidth, foldoutRight - row.x), line);
            expanded = EditorGUI.Foldout(foldoutRect, expanded, title, true);
            if (shouldShowInitButton && GUI.Button(initRect, "初始化"))
                _commonTrigger.InitUIState();
            if (GUI.Button(addRect, "+"))
                onAdd?.Invoke();
        }

        private void DrawTriggerBox(int triggerIndex)
        {
            if (triggerIndex < 0 || triggerIndex >= _triggerListProp.arraySize)
                return;

            var triggerProp = _triggerListProp.GetArrayElementAtIndex(triggerIndex);
            UIAnimationCommonTrigger.UIAnimTrigger trigger = null;
            if (_commonTrigger.TriggerList != null && triggerIndex < _commonTrigger.TriggerList.Count)
                trigger = _commonTrigger.TriggerList[triggerIndex];

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            var typeProp = triggerProp.FindPropertyRelative(nameof(UIAnimationCommonTrigger.UIAnimTrigger.triggerType));
            if (DrawTriggerHeadRow(typeProp, trigger))
            {
                _triggerListProp.DeleteArrayElementAtIndex(triggerIndex);
                EditorGUILayout.EndVertical();
                GUIUtility.ExitGUI();
            }

            DrawTriggerOptions(triggerProp);

            DrawNestedSubList(triggerProp, triggerIndex,
                nameof(UIAnimationCommonTrigger.UIAnimTrigger.uiTotalCommanderList), "UI 动画", DrawUiAnimItemGUILayout);
            DrawNestedSubList(triggerProp, triggerIndex,
                nameof(UIAnimationCommonTrigger.UIAnimTrigger.unityAnimationList), "Unity 动画",
                (itemProp, itemIndex) => DrawUnityAnimItemGUILayout(triggerIndex, itemProp, itemIndex));
            DrawNestedSubList(triggerProp, triggerIndex,
                nameof(UIAnimationCommonTrigger.UIAnimTrigger.fxObjectList), "特效", DrawFxItemGUILayout);
            DrawNestedSubList(triggerProp, triggerIndex,
                nameof(UIAnimationCommonTrigger.UIAnimTrigger.soundList), "音效", DrawSoundItemGUILayout);

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(SectionSpacing);
        }

        private void DrawTriggerOptions(SerializedProperty triggerProp)
        {
            var typeProp = triggerProp.FindPropertyRelative(nameof(UIAnimationCommonTrigger.UIAnimTrigger.triggerType));
            var triggerType = (CommonTriggerType)typeProp.intValue;
            if (triggerType >= CommonTriggerType.Custom1)
            {
                EditorGUILayout.PropertyField(
                    triggerProp.FindPropertyRelative(nameof(UIAnimationCommonTrigger.UIAnimTrigger.customTriggerName)),
                    new GUIContent("自定义动画名"));
            }

            EditorGUILayout.PropertyField(
                triggerProp.FindPropertyRelative(nameof(UIAnimationCommonTrigger.UIAnimTrigger.IsResetToInitialAfterDisable)),
                new GUIContent("Disable 时是否重置到初始状态"));
        }

        private bool DrawTriggerHeadRow(SerializedProperty typeProp, UIAnimationCommonTrigger.UIAnimTrigger trigger)
        {
            const float gap = SectionSpacing;
            float line = EditorGUIUtility.singleLineHeight;
            var row = EditorGUILayout.GetControlRect(false, line);

            float previewWidth = PreferredPreviewWidth;
            float stepWidth = TransportButtonWidth;
            float buttonsWidth = previewWidth + stepWidth * 2f + gap * 2f;
            float labelWidth = Mathf.Min(LabelWidthCap, row.width * LabelWidthRatio);
            float contentLeft = row.x + labelWidth + LabelGap;
            var deleteRect = new Rect(row.xMax - IconButtonWidth, row.y, IconButtonWidth, line);
            float buttonsRight = deleteRect.x - gap;
            float available = buttonsRight - contentLeft;
            if (available < buttonsWidth + MinPopupWidth)
            {
                float scale = Mathf.Clamp((available - MinPopupWidth) / buttonsWidth, MinButtonScale, 1f);
                previewWidth *= scale;
                stepWidth *= scale;
                buttonsWidth = previewWidth + stepWidth * 2f + gap * 2f;
            }

            var finishRect = new Rect(buttonsRight - stepWidth, row.y, stepWidth, line);
            var resetRect = new Rect(finishRect.x - gap - stepWidth, row.y, stepWidth, line);
            var previewRect = new Rect(resetRect.x - gap - previewWidth, row.y, previewWidth, line);
            float popupWidth = Mathf.Max(MinPopupWidth, previewRect.x - gap - contentLeft);
            if (contentLeft + popupWidth > previewRect.x - gap)
                popupWidth = Mathf.Max(NarrowPopupWidth, previewRect.x - gap - contentLeft);
            var popupRect = new Rect(contentLeft, row.y, popupWidth, line);
            var labelRect = new Rect(row.x, row.y, labelWidth, line);

            EditorGUI.LabelField(labelRect, "触发条件");
            EditorGUI.BeginChangeCheck();
            typeProp.enumValueIndex = EditorGUI.Popup(popupRect, typeProp.enumValueIndex, typeProp.enumDisplayNames);
            if (EditorGUI.EndChangeCheck())
            {
                serializedObject.ApplyModifiedProperties();
                if (trigger != null)
                {
                    trigger.TypeChange();
                    OnTriggerTypeChange(trigger);
                }
            }

            var previewColor = GUI.backgroundColor;
            GUI.backgroundColor = PreviewButtonColor;
            if (GUI.Button(previewRect, "预览") && trigger != null)
                trigger.Preview();
            GUI.backgroundColor = previewColor;
            if (GUI.Button(resetRect, "|<") && trigger != null)
                trigger.Reset();
            if (GUI.Button(finishRect, ">|") && trigger != null)
                trigger.Finish();
            return GUI.Button(deleteRect, "×");
        }

        private static string GetNestedListKey(int triggerIndex, string relativeName)
        {
            return triggerIndex + "_" + relativeName;
        }

        private void DrawNestedSubList(SerializedProperty triggerProp, int triggerIndex, string relativeName,
            string title, System.Action<SerializedProperty, int> drawElement)
        {
            var listProp = triggerProp.FindPropertyRelative(relativeName);
            if (listProp == null)
                return;

            string key = GetNestedListKey(triggerIndex, relativeName);
            if (!_nestedListExpanded.TryGetValue(key, out bool subExpanded))
                subExpanded = true;

            DrawSectionHeader(ref subExpanded, title, () => listProp.InsertArrayElementAtIndex(listProp.arraySize),
                false);

            _nestedListExpanded[key] = subExpanded;
            if (!subExpanded)
                return;

            for (int i = 0; i < listProp.arraySize; i++)
            {
                var itemProp = listProp.GetArrayElementAtIndex(i);
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                EditorGUILayout.BeginVertical();
                drawElement(itemProp, i);
                EditorGUILayout.EndVertical();

                var slot = GUILayoutUtility.GetRect(IconButtonWidth, EditorGUIUtility.singleLineHeight,
                    GUILayout.Width(IconButtonWidth), GUILayout.ExpandHeight(true));
                var deleteRect = new Rect(slot.x, slot.y + Mathf.Max(0f, (slot.height - NestedDeleteSize) * 0.5f),
                    IconButtonWidth, NestedDeleteSize);
                if (GUI.Button(deleteRect, "×"))
                {
                    listProp.DeleteArrayElementAtIndex(i);
                    EditorGUILayout.EndHorizontal();
                    break;
                }
                EditorGUILayout.EndHorizontal();
            }
        }

        private static void DrawUiAnimItemGUILayout(SerializedProperty itemProp, int itemIndex)
        {
            EditorGUILayout.PropertyField(
                itemProp.FindPropertyRelative(nameof(UIAnimationCommonTrigger.UIAnimTrigger_UIAnim.uiTotalCommander)),
                new GUIContent("UI 动画总控"));
            EditorGUILayout.PropertyField(
                itemProp.FindPropertyRelative(nameof(UIAnimationCommonTrigger.UIAnimTrigger_UIAnim.delay)),
                new GUIContent("延迟"));
        }

        private void DrawUnityAnimItemGUILayout(int triggerIndex, SerializedProperty itemProp, int itemIndex)
        {
            UIAnimationCommonTrigger.UIAnimTrigger_UnityAnim liveItem = null;
            if (_commonTrigger.TriggerList != null && triggerIndex < _commonTrigger.TriggerList.Count)
            {
                var t = _commonTrigger.TriggerList[triggerIndex];
                if (t?.unityAnimationList != null && itemIndex < t.unityAnimationList.Count)
                    liveItem = t.unityAnimationList[itemIndex];
            }

            var animProp = itemProp.FindPropertyRelative(nameof(UIAnimationCommonTrigger.UIAnimTrigger_UnityAnim.animation));
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(animProp, new GUIContent("Animation"));
            if (EditorGUI.EndChangeCheck() && liveItem != null)
                liveItem.OnAniChanged();

            DrawTargetClipField(itemProp, liveItem);
            EditorGUILayout.PropertyField(
                itemProp.FindPropertyRelative(nameof(UIAnimationCommonTrigger.UIAnimTrigger_UnityAnim.delay)),
                new GUIContent("延迟"));
        }

        private void DrawFxItemGUILayout(SerializedProperty itemProp, int itemIndex)
        {
            var fxProp = itemProp.FindPropertyRelative(nameof(UIAnimationCommonTrigger.UIAnimTrigger_FxObject.fxObject));
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(fxProp, new GUIContent("特效"));
            if (EditorGUI.EndChangeCheck())
                ValidateFxObjectAssignment(itemProp);

            EditorGUILayout.PropertyField(
                itemProp.FindPropertyRelative(nameof(UIAnimationCommonTrigger.UIAnimTrigger_FxObject.delay)),
                new GUIContent("延迟"));
            EditorGUILayout.PropertyField(
                itemProp.FindPropertyRelative(nameof(UIAnimationCommonTrigger.UIAnimTrigger_FxObject.fxLayer)),
                new GUIContent("层级"));
        }

        private static void DrawSoundItemGUILayout(SerializedProperty itemProp, int itemIndex)
        {
            EditorGUILayout.PropertyField(
                itemProp.FindPropertyRelative(nameof(UIAnimationCommonTrigger.UIAnimTrigger_SoundObject.wwiseEvent)),
                new GUIContent("Wwise 事件名"));
            EditorGUILayout.PropertyField(
                itemProp.FindPropertyRelative(nameof(UIAnimationCommonTrigger.UIAnimTrigger_SoundObject.delay)),
                new GUIContent("延迟"));
        }

        private void DrawTargetClipField(SerializedProperty itemProp,
            UIAnimationCommonTrigger.UIAnimTrigger_UnityAnim liveItem)
        {
            var clipProp = itemProp.FindPropertyRelative(nameof(UIAnimationCommonTrigger.UIAnimTrigger_UnityAnim.targetClip));
            if (liveItem == null)
            {
                EditorGUILayout.PropertyField(clipProp, new GUIContent("Target Clip"));
                return;
            }

            var clips = liveItem.GetAllClips();
            if (clips == null || clips.Count == 0)
            {
                EditorGUILayout.Popup(new GUIContent("Target Clip"), 0, new[] { "Null" });
                return;
            }

            int currentIndex = 0;
            if (liveItem.targetClip != null)
            {
                for (int c = 0; c < clips.Count; c++)
                {
                    if (clips[c] == liveItem.targetClip)
                    {
                        currentIndex = c;
                        break;
                    }
                }
            }

            var names = new string[clips.Count];
            for (int c = 0; c < clips.Count; c++)
                names[c] = clips[c] != null ? clips[c].name : "Null";

            EditorGUI.BeginChangeCheck();
            int next = EditorGUILayout.Popup(new GUIContent("Target Clip"), currentIndex, names);
            if (EditorGUI.EndChangeCheck())
                liveItem.targetClip = clips[next];
        }

        private void ValidateFxObjectAssignment(SerializedProperty fxItemProp)
        {
            if (Application.isPlaying)
                return;

            var fxObjectProp = fxItemProp.FindPropertyRelative(nameof(UIAnimationCommonTrigger.UIAnimTrigger_FxObject.fxObject));
            var fxObject = fxObjectProp.objectReferenceValue as GameObject;
            if (fxObject == null)
                return;

            if (fxObject.GetComponent<UIParticle>() == null && fxObject.GetComponent<UnityEngine.UI.Graphic>() != null)
            {
                EditorUtility.DisplayDialog("", "特效根节点不能挂 UGUI 组件。", "确定");
                fxObjectProp.objectReferenceValue = null;
                return;
            }

            if (fxObject.transform.parent != null)
            {
                var layerProp = fxItemProp.FindPropertyRelative(nameof(UIAnimationCommonTrigger.UIAnimTrigger_FxObject.fxLayer));
                layerProp.intValue = (int)UIAnimationCommonTrigger.FxUIDepthType.Default;
            }
        }

        private void WireInspectorAfterDraw()
        {
            if (_commonTrigger?.InitStateItemList != null)
            {
                foreach (var initItem in _commonTrigger.InitStateItemList)
                {
                    if (initItem != null)
                        initItem.OnBeginEndChange = _commonTrigger.InitUIState;
                }
            }

            if (_commonTrigger?.TriggerList == null)
                return;

            foreach (var trigger in _commonTrigger.TriggerList)
            {
                if (trigger == null)
                    continue;

                if (trigger.OnTypeChange == null)
                    trigger.OnTypeChange = OnTriggerTypeChange;
                if (trigger.OnPreview == null)
                    trigger.OnPreview = OnTriggerPreviewClicked;
                if (trigger.OnReset == null)
                    trigger.OnReset = OnTriggerResetClicked;
                if (trigger.OnFinish == null)
                    trigger.OnFinish = OnTriggerFinishClicked;
            }
        }
    }
}