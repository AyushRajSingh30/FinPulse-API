using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.DTOs.ResponseDto;

namespace FinPulse.Application.Interfaces.Services
{
    public interface IFinanceCategoryService
    {
        Task<List<FinanceCategoryResponseDto>> GetCategoriesAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default);
        Task<FinanceCategoryResponseDto> CreateCategoryAsync(LoggingProperties loggingProperties, FinanceCategoryCreateDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteCategoryAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
    }
}
