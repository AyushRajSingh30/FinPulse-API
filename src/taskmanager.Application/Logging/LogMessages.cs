namespace taskmanager.Application.Logging
{
    /// <summary>
    /// @ tell serilog to destructure the object and log its properties instead of calling ToString() on it.
    /// </summary>

    public class LogMessages
    {
        public const string RequestReceived = "Request received for {@URI} with Body: {@Body}";
        public const string ApiRequestCompleted = "API {@HttpMethod} {@Endpoint} {@MethodName} in {@DurationMs}ms";
        public const string MethodExecutionStart = "Method name: {@MethodName} start at: {DurationMs}";
        public const string MethodExecutionEnd = "Method name: {@MethodName} end at: {DurationMs}";

        //Error
        public const string Error = "Status Code: {@StatusCode} with error message: {@Error}";
        public const string ErrorOccurred = "Error occurred in method: {@MethodName}, Error: {@Error}";
        /// <summary>Logged at Warning for 4xx AppException (client / business-rule errors).</summary>
        public const string AppExceptionOccurred = "Client error in {MethodName}: HTTP {StatusCode} â€” {Message}";


    }
}