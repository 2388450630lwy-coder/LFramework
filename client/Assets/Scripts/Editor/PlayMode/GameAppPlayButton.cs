using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Editor.Common
{
    [InitializeOnLoad]
    public static class GameAppPlayButton
    {
        private const string ToolbarPath = "游戏框架/开始游戏";
        private const string GameScenePath = "Assets/GameRes/Art/Scenes/GameApp.unity";
        private const string PendingKey = "GameAppPlayButton.IsPending";
        private const string PreviousSceneKey = "GameAppPlayButton.PreviousStartScene";
        private const string ButtonText = "开始游戏";
        private const float ButtonPadding = 8f;
        private const float ButtonRadius = 3f;

        private static readonly Color DefaultBackground = new Color32(80, 80, 80, 255);
        private static readonly Color HoverBackground = new Color32(100, 100, 100, 255);
        private static readonly Color PressedBackground = new Color32(60, 60, 60, 255);
        private static readonly Color DisabledBackground = new Color32(65, 65, 65, 255);
        private static MainToolbarButton _button;
        private static Button _styledButton;
        private static double _nextStyleCheck;
        private static bool _isHovered;
        private static bool _isPressed;

        static GameAppPlayButton()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.update += OnEditorUpdate;
        }

        [MainToolbarElement(ToolbarPath, defaultDockPosition = MainToolbarDockPosition.Middle)]
        public static MainToolbarElement CreateButton()
        {
            var icon = EditorGUIUtility.IconContent("PlayButton").image as Texture2D;
            var content = new MainToolbarContent(ButtonText, icon, "从 GameApp 场景运行，停止后回到原编辑场景");
            _button = new MainToolbarButton(content, StartGame)
            {
                enabled = CanStartGame()
            };
            return _button;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
                RestoreStartScene();

            UpdateButton();
            ApplyButtonStyle();
        }

        private static void ApplyButtonStyle()
        {
            if (_styledButton != null && _styledButton.panel != null)
            {
                UpdateButtonBackground();
                return;
            }

            if (EditorApplication.timeSinceStartup < _nextStyleCheck || EditorApplication.isUpdating)
                return;

            _nextStyleCheck = EditorApplication.timeSinceStartup + 1d;
            foreach (EditorWindow window in Resources.FindObjectsOfTypeAll<EditorWindow>())
            {
                if (window.GetType().Name != "MainToolbarWindow")
                    continue;

                window.rootVisualElement.Query<Button>().ForEach(button =>
                {
                    bool hasButtonText = button.text == ButtonText;
                    button.Query<TextElement>().ForEach(label => hasButtonText |= label.text == ButtonText);
                    if (!hasButtonText)
                        return;

                    _styledButton = button;
                    ConfigureButtonStyle(button);
                });
            }
        }

        private static void ConfigureButtonStyle(Button button)
        {
            _isHovered = false;
            _isPressed = false;
            button.style.paddingLeft = ButtonPadding;
            button.style.paddingRight = ButtonPadding;
            button.style.borderTopLeftRadius = ButtonRadius;
            button.style.borderTopRightRadius = ButtonRadius;
            button.style.borderBottomLeftRadius = ButtonRadius;
            button.style.borderBottomRightRadius = ButtonRadius;
            button.RegisterCallback<PointerEnterEvent>(_ => _isHovered = true);
            button.RegisterCallback<PointerLeaveEvent>(_ =>
            {
                _isHovered = false;
                _isPressed = false;
            });
            button.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button == 0)
                    _isPressed = true;
            }, TrickleDown.TrickleDown);
            button.RegisterCallback<PointerUpEvent>(_ => _isPressed = false, TrickleDown.TrickleDown);
            button.RegisterCallback<PointerCaptureOutEvent>(_ => _isPressed = false);
            UpdateButtonBackground();
        }

        private static void UpdateButtonBackground()
        {
            Color background = DefaultBackground;
            if (!_styledButton.enabledInHierarchy)
                background = DisabledBackground;
            else if (_isPressed)
                background = PressedBackground;
            else if (_isHovered)
                background = HoverBackground;

            if (_styledButton.style.backgroundColor.value != background)
                _styledButton.style.backgroundColor = background;
        }

        private static void OnEditorUpdate()
        {
            // SessionState 跨脚本重载保留，也能在启动失败或取消进入 Play 时清理临时设置。
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
                RestoreStartScene();

            UpdateButton();
            ApplyButtonStyle();
        }

        private static void StartGame()
        {
            if (!CanStartGame())
                return;

            SceneAsset scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(GameScenePath);
            if (scene == null)
            {
                Debug.LogError($"[GameAppPlayButton] 开始游戏失败，找不到场景：{GameScenePath}");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            SceneAsset previousScene = EditorSceneManager.playModeStartScene;
            SessionState.SetString(PreviousSceneKey, AssetDatabase.GetAssetPath(previousScene));
            SessionState.SetBool(PendingKey, true);

            try
            {
                // 不在编辑模式切换场景，由 Unity 保留场景组合和 Scene 视图的编辑位置。
                EditorSceneManager.playModeStartScene = scene;
                EditorApplication.isPlaying = true;
            }
            catch (Exception exception)
            {
                RestoreStartScene();
                Debug.LogException(exception);
            }

            UpdateButton();
        }

        private static void RestoreStartScene()
        {
            if (!SessionState.GetBool(PendingKey, false))
                return;

            string previousPath = SessionState.GetString(PreviousSceneKey, string.Empty);
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previousPath)
                ? null
                : AssetDatabase.LoadAssetAtPath<SceneAsset>(previousPath);
            SessionState.EraseBool(PendingKey);
            SessionState.EraseString(PreviousSceneKey);
        }

        private static void UpdateButton()
        {
            bool canStart = CanStartGame();
            if (_button == null || _button.enabled == canStart)
                return;

            _button.enabled = canStart;
            MainToolbar.Refresh(ToolbarPath);
        }

        private static bool CanStartGame()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode
                && !EditorApplication.isCompiling
                && !EditorApplication.isUpdating;
        }
    }
}
