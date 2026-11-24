# AnnouncementManager

L4 启动公告。本身不保存公告正文，数据在 `AnnouncementModel`。源码位于 `Assets/Scripts/HotPatch/Core/Announcement`。对外入口：`AnnouncementManager.Instance`。

## 职责概览

- **启动任务**：`Load` 对应队列名 `LoadAnnouncement`，内部调用 `AnnouncementModel.PrepareForLaunchAsync`。
- **展示**：加载队列完成后，`GameLoadCtrl` 调用 `TryOpenLaunchAnnouncementAboveIfReady`。缓存可展示时，用 `OpenAbove` 打开公告界面。
- **失败**：准备被取消或抛错时仍完成队列回调，避免启动卡住。

## 关键路径

| 文件 | 说明 |
|------|------|
| `Core/Announcement/AnnouncementManager.cs` | 对外入口 |
| `GamePlay/Model/Announcement/AnnouncementModel.cs` | 公告数据与缓存 |
| `Core/Common/GameLoadCtrl.cs` | 启动结束后尝试打开公告 |
