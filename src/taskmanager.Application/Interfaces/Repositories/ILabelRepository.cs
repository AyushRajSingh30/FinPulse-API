using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Domain.Entities;

namespace taskmanager.Application.Interfaces.Repositories
{
    public interface ILabelRepository
    {
        Task<LabelItem> CreateAsync(LoggingProperties loggingProperties, LabelItem label, CancellationToken cancellationToken = default);
        Task<LabelItem?> GetByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
        Task<LabelItem?> GetByNameAsync(LoggingProperties loggingProperties, string name, CancellationToken cancellationToken = default);
        Task<(List<LabelItem> Items, long TotalCount)> GetLabelsAsync(LoggingProperties loggingProperties, LabelFilterDto filter, CancellationToken cancellationToken = default);
        Task<LabelItem> UpdateAsync(LoggingProperties loggingProperties, LabelItem label, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
    }
}
