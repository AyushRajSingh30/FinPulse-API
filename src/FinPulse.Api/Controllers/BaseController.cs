using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using Microsoft.AspNetCore.Mvc;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.ResponseDto;
using FinPulse.Application.Logging;
using FinPulse.Domain.Exceptions;

namespace FinPulse.Api.Controllers
{
    /// <summary>
    /// Base controller that provides common utility methods for all API controllers, 
    /// such as initializing the request-specific logging context and executing actions with unified error handling.
    /// </summary>
    [Controller]
    [ExcludeFromCodeCoverage]
    public abstract class BaseController : ControllerBase
    {

        /// <summary>
        /// Initializes and returns a request-specific logging context containing a unique 
        /// Correlation ID, the HTTP request method, and the target request endpoint path.
        /// This allows developers to enrich log context (e.g., via Serilog) and trace 
        /// request life cycles across systems.
        /// </summary>
        /// <returns>An instance of <see cref="LoggingProperties"/> containing request metadata.</returns>
        protected LoggingProperties InitializeLoggingProperties()
        {
            var authUser = HttpContext.Items["User"] as AuthUserDto;

            return new LoggingProperties
            {
                CorrelationId = Guid.NewGuid(),
                HttpMethod = HttpContext.Request.Method,
                EndPoint = HttpContext.Request.Path,
                UserID = authUser?.UserId ?? string.Empty,
                CompanyId = authUser?.CompanyId ?? string.Empty
            };
        }

        /// <summary>
        /// Executes a controller action with standardized timing, structured logging, and exception-to-HTTP-response mapping.
        /// </summary>
        protected async Task<IActionResult> ExecuteAsync<T>(
            Serilog.ILogger logger,
            string actionName,
            object? requestLogData,
            HttpStatusCode successStatusCode,
            string successMessage,
            Func<LoggingProperties, Task<T>> action,
            bool includeData = true)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, requestLogData ?? new { }, logger, actionName, watch);

                var result = await action(loggingProperties);
                response.StatusCode = (int)successStatusCode;
                response.Message = successMessage;
                response.Data = result;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, actionName, logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, actionName, logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, logger, actionName, watch);
            }

            if (includeData)
            {
                return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError });
        }
    }
}
