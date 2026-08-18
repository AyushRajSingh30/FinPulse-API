using leadtracker.Application.DTOs.Common;
using leadtracker.Application.DTOs.RequestDto;
using leadtracker.Application.DTOs.ResponseDto;
using leadtracker.Domain.Entities;

namespace leadtracker.Application.Interfaces.Repositories
{
    public interface ITaskRepository
    {
        /// <summary>
        /// Asynchronously creates a new task.
        /// </summary>
        Task<TaskItem> CreateAsync(LoggingProperties loggingProperties, TaskItem task, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves a task by its ID.
        /// </summary>
        Task<TaskItem?> GetByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves tasks matching filter criteria using database projection.
        /// </summary>
        Task<(List<TaskListDto> Items, long TotalCount)> GetTasksAsync(LoggingProperties loggingProperties, TaskFilterDto filter, string? userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves dashboard analytics data for tasks.
        /// </summary>
        Task<TaskDashboardAnalyticsDto> GetAnalyticsAsync(LoggingProperties loggingProperties, string? userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously updates an existing task.
        /// </summary>
        Task<TaskItem> UpdateAsync(LoggingProperties loggingProperties, TaskItem task, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously deletes a task by its ID.
        /// </summary>
        Task<bool> DeleteAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
    }
}
