namespace leadtracker.Application.DTOs.Common
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class LoggingProperties
    {
        public Guid CorrelationId { get; set; }
        public string HttpMethod { get; set; } = string.Empty;
        public string EndPoint { get; set; } = string.Empty;
        public string? UserID { get; set; }
        public string? CompanyId { get; set; }

        // Message & Context Properties
        public string? URI { get; set; }
        public string? Body { get; set; }
        public string? RequestBody { get; set; }
        public string? ResponseBody { get; set; }
        public string? Error { get; set; }
        public string? ExceptionType { get; set; }
        public int? StatusCode { get; set; }
        public string? RequestUri { get; set; }
        public string? MethodName { get; set; }
        public long? DurationMs { get; set; }
        public string? Message { get; set; }
    }
}
