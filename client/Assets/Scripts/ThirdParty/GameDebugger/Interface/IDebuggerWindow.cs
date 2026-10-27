namespace Debugger
{
    public interface IDebuggerWindow
    {
        void Init();

        // 进入调试器窗口。
        void Enter();

        /// <summary>
        /// 调试器窗口轮询。
        /// </summary>
        /// <param name="elapseSeconds">逻辑流逝时间，以秒为单位</param>
        /// <param name="realElapseSeconds">真实流逝时间，以秒为单位</param>
        void Update(float elapseSeconds, float realElapseSeconds);

        //调试器窗口绘制。
        void Draw();

        //离开调试器窗口。
        void Leave();

        //销毁调试器窗口。
        void Dispose();
    }
}