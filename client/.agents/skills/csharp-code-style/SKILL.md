---
name: csharp-code-style
description: Apply this project's mandatory C# conventions when creating, modifying, refactoring, reviewing, or completing any .cs file, including Unity Editor and runtime code. Covers naming, formatting, method structure, null handling, lifecycle, async code, logging, comments, and final self-review.
---

# C# Code Style

Apply correctness first, readability second, and formatting consistency third. Preserve existing business behavior unless the user explicitly requests a semantic change. Minimize additions and edits; remove redundant code or comments when appropriate.

## Naming and formatting

- Use `PascalCase` for types, methods, properties, events, and public fields.
- Use `camelCase` for locals and parameters, `_camelCase` for private fields, and `I` + `PascalCase` for interfaces.
- Prefix booleans with `is`, `has`, `can`, or `should`; name event callbacks `OnXxx`.
- Give constants meaningful names; avoid magic numbers, strings, and configuration IDs.
- Make `TryGetXxx` and `TryParseXxx` return `bool` and return the value through `out`.
- Use Allman braces, four-space indentation, explicit access modifiers, and spaces around operators.
- Prefer ordinary method bodies over expression-bodied members when brevity reduces clarity.
- **Line length**: use **120 characters** as a soft limit. Keep one line when it fits; wrap only when it exceeds the limit or hurts readability.
- **Argument wrapping** (applies to **`Assets/Scripts/Editor/**` too—no Editor exception):
  - Do not use one argument per line unless necessary (`wrap_every_parameter`).
  - **Do not break after `(` for single-argument calls**: for `throw new ...(...)`, `Log` / `LogError` / `LogWarning(...)`, etc., keep the entire call on one line.
  - **Do not break after `=` for single-expression assignments**: for `string message = $"...`, keep the entire assignment on one line. If it still exceeds **120 characters**, allow a slightly long single line, or break at `+` when concatenating strings—not after `=` or `(`.
  - When wrapping: break before the line exceeds **120 characters**; keep as many arguments as fit on the first line; continue remaining arguments on the next line with **+4 spaces** from the statement start (often break before trailing `GUILayout.*` options).
  - Break binary expressions before operators; break long member chains one `.` per line.
- Follow a file's established style when it does not conflict with these rules.

## Structure and control flow

- Keep methods focused, preferably below roughly 50 lines.
- Extract behavior when nesting exceeds three levels or a method mixes multiple phases.
- Use guard clauses and place null checks before the main path.
- Omit braces only for a single simple statement and keep both branches consistent.
- Order members as constants, static fields, instance fields, properties, constructors, lifecycle methods, public methods, event wiring, core private methods, then helpers.
- Prefer one responsibility per file. Put stateless helpers in static classes and stateful behavior in explicit services or models.
- Avoid adding more responsibilities to oversized `partial` classes; extract collaborators where practical.
- Do not over-encapsulate. Do not overuse lambdas, especially when they waste memory.

## Lifecycle, async, and failures

- Keep allocation/release and event subscribe/unsubscribe operations symmetric.
- Dispose `IDisposable` resources with `using` or `await using` where appropriate.
- Use `async`/`await`; return `Task` or `Task<T>`, or `UniTask` only where the project already uses it.
- Use the `Async` suffix. Do not use `async void` except for event handlers.
- Make fire-and-forget explicit. Put its failure handling in a base class or a place the user specifies, not in a new try-catch at each call site.
- Do not add try-catch casually. Generally add try-catch only in a base class, or where the user specifies it.
- Do not swallow exceptions. When a catch exists, handle, translate, or rethrow it.
- Do not throw casually in runtime paths (helpers, UI, gameplay). For recoverable config/data/format errors, log with `GameLogger.LogError` (include type/method and relevant IDs or values) and return a safe fallback (`null`, `false`, `0`, empty collection). Reserve `throw` for startup/bootstrap invariants the user or spec requires to abort (for example `GlobalData.Initialize`), or explicit caller contracts that must fail fast.
- Include operation name and relevant IDs/state in error logs; do not use logs as control flow.

## Comments

- Prefer expressive code over comments.
- Comment business reasons, compatibility constraints, and non-obvious edge cases, not surface-level actions.
- Remove dead commented-out code.

## Final review

Before completing C# work, check:

- Changes stay within the requested scope; redundant content was removed when touched.
- Names and constants are meaningful.
- Methods are focused and nesting is shallow.
- Null, error, cancellation, and lifecycle paths are handled.
- New try-catch appears only in a base class or a place the user specified.
- Async signatures are correct.
- Logs include useful context.
- Comments explain only necessary `why` information.
- Relevant compilation or tests have been run.
- No over-encapsulation, and no lambdas that allocate unnecessarily.
