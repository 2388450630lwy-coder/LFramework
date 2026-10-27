---
name: unity-editor-layout
description: Apply this project's Unity Editor window architecture and layout rules when creating, modifying, or reviewing EditorWindow, IMGUI, UI Toolkit, GraphView, toolbar, pane, or status-bar code under Assets/Scripts/Editor. Enforces Game.Editor.Common, a simple native Unity layout, Session/Command composition, menu naming, dirty state, and editor UI validation.
---

# Unity Editor Layout

Use `$csharp-code-style` together with this skill for every C# change (including wrapping: **120-character soft limit**, break before overflow, **+4-space continuation**; Editor has no separate formatting exception).

## Framework boundary

- Reuse `Assets/Scripts/Editor/Common/` and namespace `Game.Editor.Common`.
- Make pure IMGUI windows inherit `GameEditorWindow`; fill its slots instead of recreating `OnGUI` chrome.
- Use `EditorToolbar`, `EditorSplitter`, `EditorPane`, and `EditorStatusBar` for shared chrome.
- Use `IEditorSession`/`EditorSession` for status, context, dirty state, and errors.
- Use `IEditorCommand`/`EditorCommand` for operation names, availability, and execution.
- Prefer composition for complex behavior. Do not grow `GameEditorWindow` with window-specific flags or slots.
- UI Toolkit may host specialized content. Keep GraphView isolated to the graph canvas and reuse Common chrome through `IMGUIContainer`.
- Do not make Common reference Event, Luban, FSM, or other business modules.

## Simple visual hierarchy

Keep the stable layout as Toolbar → Body → optional module-specific secondary content → StatusBar.

- Use one primary toolbar in the normal state. Show an extra bar only for temporary context such as Play-mode highlighting.
- Put resource selection and frequent actions in the primary toolbar; put low-frequency configuration in a side pane.
- Do not repeat a tab name as another pane header.
- Use borderless padded content by default. Use `HelpBox` for actual grouping, empty states, warnings, and guidance.
- Do not add extra whitespace between the toolbar and body.
- Keep left panes at 240 by default, resizable from 180–360; right panes at 280, resizable from 220–400.
- Use scroll views so content remains reachable.

## Toolbar and panes

- Draw primary toolbars only with `EditorToolbar`; do not hand-write a toolbar `HorizontalScope` or use bare buttons.
- Keep save, refresh, add, and delete actions on the left; secondary actions on the right.
- Use short Chinese verb labels, usually 50–80 pixels wide, and group related commands with `EditorToolbar.Space()`.
- Disable commands through command state or `DisabledScope` while unavailable or busy.
- Use `EditorSplitter` for resizable panes.
- Use `EditorStyles.toolbarSearchField` for list search.
- Use native `EditorStyles`; do not paint custom-color toolbar or status backgrounds, introduce a custom `GUISkin`, or create a competing USS chrome.

## Content and state

- Show actionable empty states with `EditorGUILayout.HelpBox`.
- In non-Play mode, keep toolbar and status visible and show a Play-mode explanation in the content area.
- Record asset edits with `Undo.RecordObject`, mark dirty, and wrap editable controls in change checks.
- Reflect dirty state in the title (` *`), `hasUnsavedChanges`, and status bar.
- Keep the status bar to one line: status, context, `[未保存]`, and validation error count. Do not place buttons there.
- Show progress for long tasks and always clear progress UI.

## Window conventions

- Use menu paths `游戏框架/<模块>/<窗口名>` and matching short Chinese window titles.
- Use minimum sizes of at least 640×360 for standard, 960×600 for complex, and 1024×640 for graph windows.
- Support Ctrl/Cmd+S for windows with save behavior.

## Review checklist

- Common chrome is reused and the normal state has one clear primary toolbar.
- UI hierarchy contains no duplicate headings or decorative boxes.
- Panes resize and scroll correctly.
- Empty, non-Play, dirty, validation, and busy states are visible.
- Menu/title conventions and native styling are followed.
- Relevant editor assembly compilation succeeds.

Reference implementations: `EventManagerDebugWindow`, `LubanEditorWindow`, `FsmGraphWindow`, and `GameLoggerEditor`. Architecture notes live in `DevRecord/EditorFramework.md`.
