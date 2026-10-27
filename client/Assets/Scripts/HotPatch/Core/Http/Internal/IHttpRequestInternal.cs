namespace Game.Core.Internal
{
    internal interface IHttpRequestInternal
    {
        long Id { get; }

        void Abort();
    }
}
