# Project guidance

This is a Unity 6 (6000.4.2f1) C# project migrated from Unity 2022.3. Preserve unrelated user changes in the working tree and do not edit generated Unity folders such as `Library`, `Temp`, `Logs`, `obj`, `Build`, or bundled build output unless explicitly requested.

## Required project skills

- Before writing, modifying, refactoring, or reviewing any code, read and apply `.agents/skills/minimal-code-changes/SKILL.md` alongside all other applicable project instructions.

- Before creating, modifying, refactoring, or reviewing any `.cs` file, read and apply `.agents/skills/csharp-code-style/SKILL.md`.
- Before changing Unity editor UI under `Assets/Scripts/Editor`, also read and apply `.agents/skills/unity-editor-layout/SKILL.md`.
- Before creating, modifying, refactoring, or reviewing HotPatch MVSC/ECS code (Model, View, Service, Controller, Helper, UIModule, Entity, Component, System, Command), read and apply `.agents/skills/mvsc-ecs/SKILL.md`. Service只有Model能调用.
- For development logs or module documentation under `DevRecord`, use `.agents/skills/dev-record/SKILL.md`.
- For complex multi-step tasks, **ask the user first** (via **AskQuestion**) whether to use the **superpowers** workflow. Only after explicit approval, read and follow `.agents/skills/superpowers-workflow/SKILL.md`: **(1)** context + design rationale → user confirms, **(2)** AskQuestion multiple-choice clarifications, **(3)** design doc with §设计原因 / §问答记录 / §设计规格 → `writing-plans` → implement. Use plugin `systematic-debugging` and `verification-before-completion` as needed.

## Verification

- Prefer the smallest relevant build or test command.
- For editor-only C# changes, compile `Assembly-CSharp-Editor.csproj` when its generated file list is current; otherwise validate in Unity after project regeneration.
- Run `git diff --check` on files changed by the task.
- Do not commit unless the user explicitly asks.
