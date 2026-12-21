using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Domain.Entities;

namespace FinPulse.Application.Interfaces.Repositories
{
    public interface IFinanceTransactionRepository
    {
        Task<FinanceTransaction> CreateTransactionAsync(LoggingProperties loggingProperties, FinanceTransaction transaction, CancellationToken cancellationToken = default);
        Task<FinanceTransaction?> GetTransactionByIdAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);
        Task<(List<FinanceTransaction> Items, long TotalCount)> GetTransactionsPagedAsync(LoggingProperties loggingProperties, string userId, FinanceTransactionFilterDto filter, CancellationToken cancellationToken = default);
        Task<FinanceTransaction?> UpdateTransactionAsync(LoggingProperties loggingProperties, FinanceTransaction transaction, CancellationToken cancellationToken = default);
        Task<bool> DeleteTransactionAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);
        Task<List<FinanceTransaction>> GetAllTransactionsForExportAsync(LoggingProperties loggingProperties, string userId, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
        Task<decimal> GetCreditCardOutstandingAsync(LoggingProperties loggingProperties, string cardId, string userId, CancellationToken cancellationToken = default);
        Task<Dictionary<string, decimal>> GetAllCreditCardOutstandingsAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);
        Task<decimal> GetCategorySpentAsync(LoggingProperties loggingProperties, string userId, string category, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
        Task<Dictionary<string, decimal>> GetCategorySpentsBatchAsync(LoggingProperties loggingProperties, string userId, IEnumerable<string> categories, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
    }
}
