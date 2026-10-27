namespace Game.Core
{
    public readonly struct HttpRequestHandle
    {
        public long Id { get; }

        public HttpRequestHandle(long id)
        {
            Id = id;
        }

        public bool IsValid => Id > 0;
    }
}
