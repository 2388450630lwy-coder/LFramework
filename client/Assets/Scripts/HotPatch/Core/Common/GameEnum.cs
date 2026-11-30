namespace Game.Core
{
    /// <summary>
    /// 所有游戏管理器名称枚举（顺序即 Init 顺序，Release 逆序）
    /// </summary>
    public enum GameManagerName
    {
        // L0 基础设施
        EventManager = 0,
        FsmManager,
        ObjectPoolManager,
        TimerManager,
        HttpManager,
        DownloadManager,
        ResourceManager,

        // L1 运行时环境
        QualityManager,
        InputManager,
        CameraManager,
        ShaderManager,

        // L2 数据与平台
        ConfigDataManager,
        LocalizationManager,
        SDKManager,

        // L3 表现与交互
        ScenesManager,
        AudioManager,
        UIManager,
        NetWorkManager,

        // L4 业务层
        ControllerManager,
        AnnouncementManager,
        NotificationManager,

        MaxCount
    }

    public enum GameCtrlName
    {
        None = 0,
        RedDotCtrl,
        JumpCtrl,
        MaxCount
    }
}
