namespace Game.Core
{
    public sealed class DownloadResult
    {
        public bool IsSuccess { get; private set; }
        public long DownloadId { get; private set; }
        public string Url { get; private set; }
        public string SavePath { get; private set; }
        public long BytesReceived { get; private set; }
        public string ErrorMessage { get; private set; }

        public static DownloadResult Success(long downloadId, string url, string savePath, long bytesReceived)
        {
            return new DownloadResult
            {
                IsSuccess = true,
                DownloadId = downloadId,
                Url = url ?? string.Empty,
                SavePath = savePath ?? string.Empty,
                BytesReceived = bytesReceived,
                ErrorMessage = null
            };
        }

        public static DownloadResult Failure(long downloadId, string url, string savePath, string errorMessage)
        {
            return new DownloadResult
            {
                IsSuccess = false,
                DownloadId = downloadId,
                Url = url ?? string.Empty,
                SavePath = savePath ?? string.Empty,
                BytesReceived = 0,
                ErrorMessage = errorMessage ?? string.Empty
            };
        }
    }
}
