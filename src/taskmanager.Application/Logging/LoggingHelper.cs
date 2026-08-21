using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Domain.Common;
using taskmanager.Domain.Exceptions;
using System.Diagnostics;
using System.Net;
using System.Text.Json;
using ILogger = Serilog.ILogger;

namespace taskmanager.Application.Logging
{
    public static class LoggingHelper
    {
        /// <summary>
        /// Extension method to enrich Serilog logger with standard request properties.
        /// this keyWord make this method extension method of class ILogger
        /// </summary>
        public static ILogger Enrich(this ILogger logger, LoggingProperties loggingProperties)
        {
            return logger
                .ForContext(LogProperties.CorrelationId, loggingProperties.CorrelationId)
                .ForContext(LogProperties.HttpMethod, loggingProperties.HttpMethod)
                .ForContext(LogProperties.URI, loggingProperties.EndPoint);
        }

        /// <summary>
        /// Logs the incoming API request.
        /// </summary>
        /// <param name="loggingProperties">Common logging properties.</param>
        /// <param name="input">Request payload.</param>
        /// <param name="logger">Serilog logger instance.</param>
        /// <param name="methodName">Name of the method executing.</param>
        /// <param name="watch">Stopwatch instance to track duration.</param>
        public static void LogRequestReceived(LoggingProperties loggingProperties, object? input, ILogger logger, string methodName, Stopwatch watch)
        {
            var enrichedLogger = logger.Enrich(loggingProperties);

            enrichedLogger.Information(
                LogMessages.RequestReceived,
                loggingProperties.EndPoint,
                JsonSerializer.Serialize(input));

            enrichedLogger.Debug(
                LogMessages.MethodExecutionStart,
                methodName,
                watch.ElapsedMilliseconds);
        }

        /// <summary>
        /// Logs the successful completion of an API request.
        /// </summary>
        /// <param name="loggingProperties">Common logging properties.</param>
        /// <param name="logger">Serilog logger instance.</param>
        /// <param name="methodName">Name of the method executing.</param>
        /// <param name="watch">Stopwatch instance to measure request duration.</param>
        public static void LogResponseSentAndTime(LoggingProperties loggingProperties, ILogger logger, string methodName, Stopwatch watch)
        {
            watch.Stop();
            var durationMs = (long)watch.Elapsed.TotalMilliseconds;
            logger
                .ForContext(LogProperties.CorrelationId, loggingProperties.CorrelationId)
                .ForContext(LogProperties.HttpMethod, loggingProperties.HttpMethod)
                .Information(
                    LogMessages.ApiRequestCompleted,
                    loggingProperties.HttpMethod ?? "HTTP",
                    loggingProperties.EndPoint,
                    methodName,
                    durationMs);
        }

        // â”€â”€ Exception boundary â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        /// <summary>
        /// Handles an unhandled <see cref="Exception"/> (maps to 500).
        /// Always logged at Error â€” these represent unexpected server faults.
        /// </summary>
        public static void HandleException(
            Exception ex,
            ResponseDto response,
            LoggingProperties loggingProperties,
            string methodName,
            ILogger logger)
        {
            response.StatusCode = (int)HttpStatusCode.InternalServerError;
            response.Message = string.Format(AppMessage.ErrorResponse, loggingProperties.CorrelationId, DateTime.UtcNow);
            response.IsError = true;

            logger
                .ForContext(LogProperties.CorrelationId, loggingProperties.CorrelationId)
                .ForContext(LogProperties.RequestUri, loggingProperties.EndPoint)
                .ForContext(LogProperties.ExceptionType, ex.GetType().Name)
                .Error(ex, LogMessages.ErrorOccurred, methodName, ex.Message);
        }

        /// <summary>
        /// Handles a business-rule exception (typically a custom domain exception).
        /// Logged at Warning â€” these are expected client/business failures, not server faults.
        /// </summary>
        public static void HandleBusinessException(
            Exception ex,
            ResponseDto response,
            int statusCode,
            LoggingProperties loggingProperties,
            string methodName,
            Serilog.ILogger logger)
        {
            response.StatusCode = statusCode;
            response.Message = ex.Message;
            response.IsError = true;

            logger
                .ForContext(LogProperties.CorrelationId, loggingProperties.CorrelationId)
                .ForContext(LogProperties.RequestUri, loggingProperties.EndPoint)
                .ForContext(LogProperties.StatusCode, statusCode)
                .Warning(ex, LogMessages.AppExceptionOccurred, methodName, statusCode, ex.Message);
        }

        /// <summary>
        /// Handles an <see cref="AppException"/>.
        /// 4xx status codes â†’ Warning (client error, expected).
        /// 5xx status codes â†’ Error (server fault, unexpected).
        /// This distinction keeps production Error alerts actionable and low-noise.
        /// </summary>
        public static void HandleAppException(
            Exception ex,
            ResponseDto response,
            int statusCode,
            LoggingProperties loggingProperties,
            string methodName,
            Serilog.ILogger logger)
        {
            response.StatusCode = statusCode;
            response.Message = ex.Message;
            response.IsError = true;

            var ctx = logger
                .ForContext(LogProperties.CorrelationId, loggingProperties.CorrelationId)
                .ForContext(LogProperties.RequestUri, loggingProperties.EndPoint)
                .ForContext(LogProperties.StatusCode, statusCode)
                .ForContext(LogProperties.ExceptionType, ex.GetType().Name);

            if (statusCode >= 500)
                ctx.Error(ex, LogMessages.ErrorOccurred, methodName, ex.Message);
            else
                ctx.Warning(ex, LogMessages.AppExceptionOccurred, methodName, statusCode, ex.Message);
        }
    }
}