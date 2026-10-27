using System.Collections.Generic;

namespace Game.Core
{
    public sealed class HttpRequestConfig
    {
        public const int DefaultTimeoutSeconds = 30;
        public const int DefaultMaxRetryCount = 0;

        public int TimeoutSeconds = DefaultTimeoutSeconds;
        public int MaxRetryCount = DefaultMaxRetryCount;
        public string ContentType = "application/json";
        public Dictionary<string, string> Headers;

        public void Validate()
        {
            if (TimeoutSeconds <= 0)
                TimeoutSeconds = DefaultTimeoutSeconds;

            if (MaxRetryCount < 0)
                MaxRetryCount = 0;
        }

        public HttpRequestConfig Clone()
        {
            Dictionary<string, string> clonedHeaders = null;
            if (Headers != null && Headers.Count > 0)
            {
                clonedHeaders = new Dictionary<string, string>(Headers);
            }

            return new HttpRequestConfig
            {
                TimeoutSeconds = TimeoutSeconds,
                MaxRetryCount = MaxRetryCount,
                ContentType = ContentType,
                Headers = clonedHeaders
            };
        }
    }
}
