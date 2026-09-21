using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Domain.Entities;
using taskmanager.Domain.Enums;
using TaskStatus = taskmanager.Domain.Enums.TaskStatus;

namespace taskmanager.Application.Interfaces.Services
{
    /// <summary>
    /// Service interface for business logic related to tasks, filtering, pinning, and dashboard analytics.
    /// </summary>
    public interface ITaskService
    {
        /// <summary>
        /// Creates a new task item.
        /// </summary>
        Task<TaskResponseDto> CreateTaskAsync(LoggingProperties loggingProperties, CreateTaskDto dto, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a task item by its ID.
        /// </summary>
        Task<TaskResponseDto?> GetTaskByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves tasks matching filter criteria.
        /// </summary>
        Task<ListResponseDto> GetTasksAsync(LoggingProperties loggingProperties, TaskFilterDto filter, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves analytics and metrics for the dashboard using a pre-computed date range configuration.
        /// </summary>
        Task<TaskDashboardAnalyticsDto> GetDashboardAnalyticsAsync(LoggingProperties loggingProperties, DateRangeConfigDto dateRangeConfig, CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates an existing task item.
        /// </summary>
        Task<TaskResponseDto> UpdateTaskAsync(LoggingProperties loggingProperties, string id, UpdateTaskDto dto, CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates task status (Pending, InProgress, Completed).
        /// </summary>
        Task<TaskResponseDto> UpdateTaskStatusAsync(LoggingProperties loggingProperties, string id, TaskStatus status, CancellationToken cancellationToken = default);

        /// <summary>
        /// Toggles task pin state.
        /// </summary>
        Task<TaskResponseDto> TogglePinAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Deletes a task item by its ID.
        /// </summary>
        Task DeleteTaskAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Removes a label reference from all tasks.
        /// </summary>
        Task<long> RemoveLabelFromTasksAsync(LoggingProperties loggingProperties, string labelId, CancellationToken cancellationToken = default);
    }
}
