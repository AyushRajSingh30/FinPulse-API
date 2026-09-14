using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Domain.Entities;

namespace taskmanager.Application.Interfaces.Repositories
{
    /// <summary>
    /// Repository interface for performing database persistence operations on Task entities.
    /// </summary>
    public interface ITaskRepository
    {
        /// <summary>
        /// Asynchronously creates a new task.
        /// </summary>
        Task<TaskItem> CreateAsync(LoggingProperties loggingProperties, TaskItem task, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves a task by its ID with label lookups.
        /// </summary>
        Task<TaskResponseDto?> GetByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves tasks matching filter criteria using database projection.
        /// </summary>
        Task<(List<TaskListDto> Items, long TotalCount)> GetTasksAsync(LoggingProperties loggingProperties, TaskFilterDto filter, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves dashboard analytics data for tasks with optional day/date filters.
        /// </summary>
        Task<TaskDashboardAnalyticsDto> GetAnalyticsAsync(LoggingProperties loggingProperties, DashboardFilterDto? filter = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously updates an existing task.
        /// </summary>
        Task<TaskItem> UpdateAsync(LoggingProperties loggingProperties, TaskItem task, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously deletes a task by its ID.
        /// </summary>
        Task<bool> DeleteAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously removes a label reference from all tasks.
        /// </summary>
        Task<long> RemoveLabelFromTasksAsync(LoggingProperties loggingProperties, string labelId, CancellationToken cancellationToken = default);
    }
}
