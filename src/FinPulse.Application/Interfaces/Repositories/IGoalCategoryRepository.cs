using FinPulse.Application.DTOs.Common;
using FinPulse.Domain.Entities;

namespace FinPulse.Application.Interfaces.Repositories
{
    public interface IGoalCategoryRepository
    {
        Task<List<GoalCategoryItem>> GetGoalCategoriesAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);
        Task<GoalCategoryItem> CreateGoalCategoryAsync(LoggingProperties loggingProperties, GoalCategoryItem category, CancellationToken cancellationToken = default);
        Task<bool> DeleteGoalCategoryAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);
    }
}
