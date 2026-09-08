using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Domain.Entities;

namespace taskmanager.Application.Interfaces.Repositories
{
    /// <summary>
    /// Repository interface for performing database operations on Label entities.
    /// </summary>
    public interface ILabelRepository
    {
        /// <summary>
        /// Asynchronously creates a new label in the database.
        /// </summary>
        Task<LabelItem> CreateAsync(LoggingProperties loggingProperties, LabelItem label, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves a label by its unique ID.
        /// </summary>
        Task<LabelItem?> GetByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves a label by its name.
        /// </summary>
        Task<LabelItem?> GetByNameAsync(LoggingProperties loggingProperties, string name, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves paginated labels with aggregated task metrics (total, active, completed) matching filter criteria along with total count.
        /// </summary>
        Task<(List<LabelResponseDto> Items, long TotalCount)> GetLabelsAsync(LoggingProperties loggingProperties, LabelFilterDto filter, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously updates an existing label in the database.
        /// </summary>
        Task<LabelItem> UpdateAsync(LoggingProperties loggingProperties, LabelItem label, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously deletes a label from the database by its ID.
        /// </summary>
        Task<bool> DeleteAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
    }
}
