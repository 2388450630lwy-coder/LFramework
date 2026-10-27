namespace Game.Core.Internal
{
    internal interface IObjectPoolInternal : IObjectPool
    {
        object GetObject();

        bool TryReleaseObject(object obj);

        void Destroy();
    }
}
