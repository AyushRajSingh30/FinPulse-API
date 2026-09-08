using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;

namespace taskmanager.Application.Interfaces.Services
{
    /// <summary>
    /// Service interface for managing labels and tag categories for tasks.
    /// </summary>
    public interface ILabelService
    {
        /// <summary>
        /// Asynchronously creates a new label.
        /// </summary>
        Task<LabelResponseDto> CreateLabelAsync(LoggingProperties loggingProperties, CreateLabelDto dto, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves a label by its unique ID.
        /// </summary>
        Task<LabelResponseDto?> GetLabelByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves paginated labels matching filter criteria along with total count.
        /// </summary>
        Task<ListResponseDto> GetLabelsAsync(LoggingProperties loggingProperties, LabelFilterDto filter, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously updates an existing label.
        /// </summary>
        Task<LabelResponseDto> UpdateLabelAsync(LoggingProperties loggingProperties, string id, UpdateLabelDto dto, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously toggles the pin status of a label.
        /// </summary>
        Task<LabelResponseDto> TogglePinAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously deletes a label by its unique ID and detaches it from tasks.
        /// </summary>
        Task DeleteLabelAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
    }
}
