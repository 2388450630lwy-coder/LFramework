using System.Collections.Generic;

namespace Game.Core
{
    public sealed class HttpResponse
    {
        public bool IsSuccess { get; private set; }
        public long StatusCode { get; private set; }
        public string Body { get; private set; }
        public byte[] RawData { get; private set; }
        public string ErrorMessage { get; private set; }
        public IReadOnlyDictionary<string, string> ResponseHeaders { get; private set; }

        public static HttpResponse Success(long statusCode, string body, byte[] rawData,
            Dictionary<string, string> responseHeaders)
        {
            return new HttpResponse
            {
                IsSuccess = true,
                StatusCode = statusCode,
                Body = body ?? string.Empty,
                RawData = rawData,
                ErrorMessage = null,
                ResponseHeaders = responseHeaders ?? new Dictionary<string, string>()
            };
        }

        public static HttpResponse Failure(long statusCode, string errorMessage, Dictionary<string, string> responseHeaders = null)
        {
            return new HttpResponse
            {
                IsSuccess = false,
                StatusCode = statusCode,
                Body = null,
                RawData = null,
                ErrorMessage = errorMessage ?? string.Empty,
                ResponseHeaders = responseHeaders ?? new Dictionary<string, string>()
            };
        }
    }
}
