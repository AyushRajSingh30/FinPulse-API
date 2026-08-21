namespace taskmanager.Application.Logging
{
    public class LogProperties
    {
        public const string CorrelationId = "CorrelationId";
        public const string URI = "URI";
        public const string RequestBody = "RequestBody";
        public const string ResponseBody = "ResponseBody";
        public const string Body = "Body";
        public const string Error = "Error";
        public const string ExceptionType = "ExceptionType";
        public const string StatusCode = "StatusCode";
        public const string RequestUri = "RequestUri";

        // â”€â”€ Request / response metadata â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        /// <summary>HTTP verb (GET, POST, PUT, etc.) attached to every request log.</summary>
        public const string HttpMethod = "HttpMethod";
    }
}
