using System.Diagnostics;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Helpers;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;

namespace taskmanager.Application.Services
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

    /// <summary>
    /// Dashboard service responsible for aggregating metrics across domain services (such as ITaskService)
    /// for executive, operational, and team performance dashboards.
    /// </summary>
    public class DashboardService : IDashboardService
    {
        private readonly ITaskService _taskService;
        private readonly ILogger _logger;

        public DashboardService(ITaskService taskService, ILoggerProvider loggerProvider)
        {
            _taskService = taskService;
            _logger = loggerProvider.GetLogger<DashboardService>();
        }

        /// <inheritdoc />
        public async Task<TaskDashboardAnalyticsDto> GetDashboardAnalyticsAsync(LoggingProperties loggingProperties, DashboardFilterDto? filter = null, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetDashboardAnalyticsAsync), watch.ElapsedMilliseconds);

                var dateRangeConfig = DateHelper.BuildDateRangeConfig(filter);
                var analytics = await _taskService.GetDashboardAnalyticsAsync(loggingProperties, dateRangeConfig, cancellationToken);

                return analytics;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetDashboardAnalyticsAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetDashboardAnalyticsAsync), watch.ElapsedMilliseconds);
            }
        }
    }
}
