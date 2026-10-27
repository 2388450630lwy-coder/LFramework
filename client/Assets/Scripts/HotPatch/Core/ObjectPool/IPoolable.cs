namespace Game.Core
{
    public interface IPoolable
    {
        void OnGet();

        void OnRelease();
    }
}
