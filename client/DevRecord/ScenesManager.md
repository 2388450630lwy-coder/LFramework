# ScenesManager

`ScenesManager.Instance.LoadSingleAsync(location, options, cancellationToken)` 从默认资源包 Res 加载场景。Unity 以 Single 模式替换旧场景，YooAsset 在旧场景卸载时回收成功句柄。

- `LoadAdditiveAsync` 保留已加载场景。附加场景默认设为活动场景，可通过 `SceneLoadOptions.ActivateOnLoad` 关闭。
- `UnloadAsync` 可卸载由 `LoadAdditiveAsync` 加载的场景。重复附加加载已存在的场景会返回 false。
- `IsBusy` 覆盖预加载、场景加载和卸载；并发场景操作返回 false。
- 取消令牌在提交 Unity 加载前生效。提交后等待实际加载完成，再允许下一次切换。
- `SceneLoadStartEvent`、`SceneLoadProgressEvent`、`SceneLoadSucceedEvent` 和 `SceneLoadFailedEvent` 由发起操作的框架实例发布。
- 首次登录保留 GameCenter。主动登出返回 GameApp 后，常驻的 GameInit 释放旧 GameCenter，并创建新上下文。

加载入口位于 `Core/Scene/ScenesManager.cs`，预加载与场景进度位于 `Core/Scene/Internal/SceneLoadExecutor.cs`。
