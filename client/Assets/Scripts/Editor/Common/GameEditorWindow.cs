using UnityEditor;
using UnityEngine;

namespace Game.Editor.Common
{
    public abstract class GameEditorWindow : EditorWindow
    {
        private const float DefaultLeftPaneWidth = 240f;
        private const float DefaultRightPaneWidth = 280f;
        private const float MinLeftPaneWidth = 180f;
        private const float MaxLeftPaneWidth = 360f;
        private const float MinRightPaneWidth = 220f;
        private const float MaxRightPaneWidth = 400f;

        [SerializeField]
        private float _leftPaneWidth = DefaultLeftPaneWidth;

        [SerializeField]
        private float _rightPaneWidth = DefaultRightPaneWidth;

        protected virtual bool HasLeftPane
        {
            get
            {
                return false;
            }
        }

        protected virtual bool HasRightPane
        {
            get
            {
                return false;
            }
        }

        protected virtual Vector2 MinWindowSize
        {
            get
            {
                return new Vector2(640f, 360f);
            }
        }

        protected virtual IEditorSession Session
        {
            get
            {
                return null;
            }
        }

        protected virtual void OnEnable()
        {
            minSize = MinWindowSize;
        }

        protected void OnGUI()
        {
            DrawToolbar();
            DrawBody();
            DrawAfterBody();
            DrawStatusBar();
        }

        protected virtual void DrawToolbar()
        {
        }

        protected virtual void DrawLeftPane()
        {
        }

        protected virtual void DrawContent()
        {
        }

        protected virtual void DrawRightPane()
        {
        }

        protected virtual void DrawAfterBody()
        {
        }

        protected virtual void DrawStatusBar()
        {
            EditorStatusBar.Draw(Session);
        }

        private void DrawBody()
        {
            if (HasLeftPane && HasRightPane)
            {
                EditorSplitter.DrawHorizontal(ref _leftPaneWidth, MinLeftPaneWidth, MaxLeftPaneWidth, DrawLeftPane,
                    DrawContentAndRightPane);
                return;
            }

            if (HasLeftPane)
            {
                EditorSplitter.DrawHorizontal(ref _leftPaneWidth, MinLeftPaneWidth, MaxLeftPaneWidth, DrawLeftPane,
                    DrawContent);
                return;
            }

            if (HasRightPane)
            {
                EditorSplitter.DrawHorizontal(ref _rightPaneWidth, MinRightPaneWidth, MaxRightPaneWidth, DrawContent,
                    DrawRightPane, isLeftPaneFixed: false);
                return;
            }

            DrawContent();
        }

        private void DrawContentAndRightPane()
        {
            EditorSplitter.DrawHorizontal(ref _rightPaneWidth, MinRightPaneWidth, MaxRightPaneWidth, DrawContent,
                DrawRightPane, isLeftPaneFixed: false);
        }
    }
}
