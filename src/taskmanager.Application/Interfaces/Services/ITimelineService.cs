using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Domain.Enums;

namespace taskmanager.Application.Interfaces.Services
{
    public interface ITimelineService
    {
        /// <summary>
        /// Asynchronously records a new timeline activity event.
        /// </summary>
        Task<TimelineResponseDto> RecordActivityAsync(LoggingProperties loggingProperties, CreateTimelineEventDto dto, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves paginated activity timeline logs based on filter criteria.
        /// </summary>
        Task<TimelineListDto> GetTimelineAsync(LoggingProperties loggingProperties, TimelineFilterDto filter, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves a single timeline event by its ID.
        /// </summary>
        Task<TimelineResponseDto?> GetByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves activity timeline logs for a specific entity.
        /// </summary>
        Task<TimelineListDto> GetTimelineByEntityAsync(LoggingProperties loggingProperties, EntityType entityType, string entityId, int pageIndex = 1, int pageSize = 50, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves activity timeline logs performed by a specific user.
        /// </summary>
        Task<TimelineListDto> GetTimelineByUserAsync(LoggingProperties loggingProperties, string userId, int pageIndex = 1, int pageSize = 50, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously deletes a timeline activity event.
        /// </summary>
        Task<bool> DeleteTimelineEventAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
    }
}
