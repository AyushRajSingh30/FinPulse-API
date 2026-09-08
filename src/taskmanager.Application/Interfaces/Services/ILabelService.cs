using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;

namespace taskmanager.Application.Interfaces.Services
{
    public interface ILabelService
    {
        Task<LabelResponseDto> CreateLabelAsync(LoggingProperties loggingProperties, CreateLabelDto dto, CancellationToken cancellationToken = default);
        Task<LabelResponseDto?> GetLabelByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
        Task<(List<LabelResponseDto> Items, long TotalCount)> GetLabelsAsync(LoggingProperties loggingProperties, LabelFilterDto filter, CancellationToken cancellationToken = default);
        Task<LabelResponseDto> UpdateLabelAsync(LoggingProperties loggingProperties, string id, UpdateLabelDto dto, CancellationToken cancellationToken = default);
        Task DeleteLabelAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
    }
}
