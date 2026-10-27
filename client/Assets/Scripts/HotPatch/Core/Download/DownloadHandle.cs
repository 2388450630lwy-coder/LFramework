namespace Game.Core
{
    public readonly struct DownloadHandle
    {
        public long Id { get; }

        public DownloadHandle(long id)
        {
            Id = id;
        }

        public bool IsValid => Id > 0;
    }
}
