using leadtracker.Application.DTOs.Common;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics.CodeAnalysis;

namespace leadtracker.Api.Controllers
{
    /// <summary>
    /// Base controller that provides common utility methods for all API controllers, 
    /// such as initializing the request-specific logging context.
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
    }
}
