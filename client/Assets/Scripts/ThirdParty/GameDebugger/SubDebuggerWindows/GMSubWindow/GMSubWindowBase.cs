namespace Debugger
{
    public abstract class GMSubWindowBase
    {
        public virtual void OnInit() { }
        public abstract void Show();
        public virtual void OnRelease() { }
    }
}