# DownloadManager

L0 文件下载队列，基于 `UnityWebRequest`。源码位于 `Assets/Scripts/HotPatch/Core/Download`。对外入口：`DownloadManager.Instance`。

热更资源包不走这里，仍由 Patch + YooAsset 下载。

## 职责概览

- **下载**：`DownloadFileAsync` 返回 `UniTask<DownloadResult>`；`DownloadFile` 走回调并返回 `DownloadHandle`。
- **并发**：默认最多 3 路（`DefaultMaxConcurrentDownloads`），`SetMaxConcurrentDownloads` 可改。
- **取消**：`Cancel(downloadId)` / `CancelAll()`。Release 时取消全部。

## 关键路径

| 文件 | 说明 |
|------|------|
| `Core/Download/DownloadManager.cs` | 对外入口 |
| `Core/Download/Internal/DownloadQueue.cs` | 并发队列 |
| `Core/Download/DownloadResult.cs` | 成功或失败结果 |
| `Core/Download/DownloadHandle.cs` | 用于取消的下载 Id |
