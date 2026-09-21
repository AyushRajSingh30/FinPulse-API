using System.Diagnostics;
using System.Net;
using Asp.Versioning;
using taskmanager.Api.Authorization.Attributes;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using taskmanager.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace taskmanager.Api.Controllers
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/v{version:apiVersion}/[controller]")]
    [Authorize]
    public class DashboardController : BaseController
    {
        private readonly IDashboardService _dashboardService;
        private readonly ILogger _logger;

        public DashboardController(ILoggerProvider loggerHelper, IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
            _logger = loggerHelper.GetLogger<DashboardController>();
        }

        /// <summary>
        /// Retrieves dashboard analytics (total, completed, pending, in-progress, velocity graphs).
        /// Supports day filters (7, 30, 90, 365) and date filters (Year, Month).
        /// Accessible via GET /api/v1/Dashboard/dashboard-analytics or GET /api/v1/Dashboard/analytics.
        /// </summary>
        [HttpGet("dashboard-analytics")]
        [HttpGet("analytics")]
        public async Task<IActionResult> GetDashboardAnalytics([FromQuery] DashboardFilterDto? filter, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, filter, _logger, nameof(GetDashboardAnalytics), watch);

                var analytics = await _dashboardService.GetDashboardAnalyticsAsync(loggingProperties, filter, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.DashboardAnalyticsSuccess;
                response.Data = analytics;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetDashboardAnalytics), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetDashboardAnalytics), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetDashboardAnalytics), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }
    }
}
