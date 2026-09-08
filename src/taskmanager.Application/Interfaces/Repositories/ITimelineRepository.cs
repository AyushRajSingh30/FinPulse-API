using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Domain.Entities;

namespace taskmanager.Application.Interfaces.Repositories
{
    /// <summary>
    /// Repository interface for persisting and querying timeline event audit logs in the database.
    /// </summary>
    public interface ITimelineRepository
    {
        /// <summary>
        /// Asynchronously creates a new timeline event.
        /// </summary>
        Task<TimelineEvent> CreateAsync(LoggingProperties loggingProperties, TimelineEvent timelineEvent, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves a timeline event by its unique ID.
        /// </summary>
        Task<TimelineEvent?> GetByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves paginated timeline events matching filter criteria.
        /// </summary>
        Task<(List<TimelineEvent> Items, long TotalCount)> GetTimelineAsync(LoggingProperties loggingProperties, TimelineFilterDto filter, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously deletes a timeline event by its unique ID.
        /// </summary>
        Task<bool> DeleteAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
    }
}
