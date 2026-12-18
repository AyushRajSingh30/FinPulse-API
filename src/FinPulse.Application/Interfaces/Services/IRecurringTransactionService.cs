using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.DTOs.ResponseDto;

namespace FinPulse.Application.Interfaces.Services
{
    public interface IRecurringTransactionService
    {
        Task<List<RecurringTransactionResponseDto>> GetRecurringTransactionsAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default);
        Task<RecurringTransactionResponseDto> CreateRecurringTransactionAsync(LoggingProperties loggingProperties, RecurringTransactionCreateDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteRecurringTransactionAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
    }
}
