using FinPulse.Application.DTOs.Common;
using FinPulse.Domain.Entities;

namespace FinPulse.Application.Interfaces.Repositories
{
    public interface IFinancialGoalRepository
    {
        Task<FinancialGoal> CreateGoalAsync(LoggingProperties loggingProperties, FinancialGoal goal, CancellationToken cancellationToken = default);
        Task<FinancialGoal?> GetGoalByIdAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);
        Task<List<FinancialGoal>> GetGoalsByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);
        Task<FinancialGoal?> UpdateGoalAsync(LoggingProperties loggingProperties, FinancialGoal goal, CancellationToken cancellationToken = default);
        Task<bool> DeleteGoalAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);
    }
}
