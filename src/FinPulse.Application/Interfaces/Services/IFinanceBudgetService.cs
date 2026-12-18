using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.DTOs.ResponseDto;

namespace FinPulse.Application.Interfaces.Services
{
    public interface IFinanceBudgetService
    {
        Task<List<FinanceBudgetStatusDto>> GetBudgetsAsync(LoggingProperties loggingProperties, int? month, int? year, CancellationToken cancellationToken = default);
        Task<FinanceBudgetStatusDto> SetBudgetAsync(LoggingProperties loggingProperties, FinanceBudgetCreateDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteBudgetAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
    }
}
