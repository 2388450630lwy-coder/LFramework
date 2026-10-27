---
name: dev-record
description: Maintain DevRecord/DevRecord.md, DevRecord/FrameWork.md, and DevRecord/<Module>.md. Use when the user asks to log development work, write a daily summary, update DevRecord, document a module, or maintain the framework index.
---

# Development Record

Use Simplified Chinese unless the existing document establishes another language.

## Daily log

1. Infer only verifiable completed work from the current conversation and optional `git` summary. Mark uncertainty instead of inventing details.
2. If needed, ask once for all missing items: work in progress, blockers/risks, next steps, and notes. Do not repeat questions already answered.
3. Update `DevRecord/DevRecord.md`. Keep newest dates first and merge repeated updates into one section for the day.
4. Follow the existing file style. Otherwise use:

```markdown
## YYYY-MM-DD（周几）

### 今日完成
- ...

### 进行中 / 待跟进
- ...

### 阻塞与风险
- ...

### 后续计划
- ...

### 备注
- ...
```

Use the conversation date when supplied, otherwise the local date. For empty sections, follow the file's existing choice of omitting them or writing `无`.

## Module documents

- Ask once whether the user wants a module document when this was not already requested.
- Create or incrementally update `DevRecord/<Module>.md` with design decisions, key paths, public API conventions, and known issues.
- Suggest a module filename from the changed paths when the user is unsure.
- After changing a module document, offer to update `DevRecord/FrameWork.md` unless the user already requested or declined it.
- Keep `FrameWork.md` at index level: module name, one-line responsibility, and link. Do not duplicate module documentation.
- Do not automatically duplicate entries into legacy root files such as `DevDocs.md`.
