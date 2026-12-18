using FinPulse.Application.DTOs.Common;
using FinPulse.Domain.Entities;

namespace FinPulse.Application.Interfaces.Repositories
{
    public interface IFinanceBudgetRepository
    {
        Task<List<FinanceBudget>> GetBudgetsAsync(LoggingProperties loggingProperties, string userId, int month, int year, CancellationToken cancellationToken = default);
        Task<FinanceBudget> CreateOrUpdateBudgetAsync(LoggingProperties loggingProperties, FinanceBudget budget, CancellationToken cancellationToken = default);
        Task<bool> DeleteBudgetAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);
    }
}
