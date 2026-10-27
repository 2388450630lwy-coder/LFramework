namespace Game.Core.Internal
{
    internal sealed class MobileControlHUDController
    {
        public bool IsVisible { get; private set; }

        public void SetVisible(bool visible)
        {
            IsVisible = visible;
        }

        public void Release()
        {
            IsVisible = false;
        }
    }
}
