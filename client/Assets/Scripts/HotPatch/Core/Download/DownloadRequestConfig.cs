namespace Game.Core
{
    public sealed class DownloadRequestConfig
    {
        public const int DefaultTimeoutSeconds = 60;

        public int TimeoutSeconds { get; set; } = DefaultTimeoutSeconds;

        public void Validate()
        {
            if (TimeoutSeconds <= 0)
                TimeoutSeconds = DefaultTimeoutSeconds;
        }

        public DownloadRequestConfig Clone()
        {
            return new DownloadRequestConfig
            {
                TimeoutSeconds = TimeoutSeconds
            };
        }
    }
}
