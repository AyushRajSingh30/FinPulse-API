using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.DTOs.ResponseDto;

namespace FinPulse.Application.Interfaces.Services
{
    public interface IFinanceTransactionService
    {
        Task<FinanceTransactionResponseDto> CreateTransactionAsync(LoggingProperties loggingProperties, FinanceTransactionCreateDto dto, CancellationToken cancellationToken = default);
        Task<FinanceTransactionResponseDto> GetTransactionByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
        Task<FinanceTransactionsPagedDto> GetTransactionsPagedAsync(LoggingProperties loggingProperties, FinanceTransactionFilterDto filter, CancellationToken cancellationToken = default);
        Task<FinanceTransactionResponseDto> UpdateTransactionAsync(LoggingProperties loggingProperties, string id, FinanceTransactionUpdateDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteTransactionAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
        Task<byte[]> ExportTransactionsCsvAsync(LoggingProperties loggingProperties, DateTime? startDate, DateTime? endDate, CancellationToken cancellationToken = default);
    }
}
