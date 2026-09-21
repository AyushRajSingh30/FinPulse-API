using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;

namespace taskmanager.Application.Interfaces.Services
{
    /// <summary>
    /// Service interface for business logic related to dashboard analytics and metric aggregations.
    /// </summary>
    public interface IDashboardService
    {
        /// <summary>
        /// Retrieves aggregated analytics and metrics for the dashboard with optional time filters (days, year, month).
        /// </summary>
        Task<TaskDashboardAnalyticsDto> GetDashboardAnalyticsAsync(LoggingProperties loggingProperties, DashboardFilterDto? filter = null, CancellationToken cancellationToken = default);
    }
}
