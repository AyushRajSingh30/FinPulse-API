using FinPulse.Application.DTOs.Common;
using FinPulse.Domain.Entities;

namespace FinPulse.Application.Interfaces.Repositories
{
    public interface IRecurringTransactionRepository
    {
        Task<List<RecurringTransaction>> GetRecurringAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);
        Task<RecurringTransaction> CreateRecurringAsync(LoggingProperties loggingProperties, RecurringTransaction recurring, CancellationToken cancellationToken = default);
        Task<bool> DeleteRecurringAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);
    }
}
