using FinPulse.Application.DTOs.Common;
using FinPulse.Domain.Entities;

namespace FinPulse.Application.Interfaces.Repositories
{
    public interface IFinanceCategoryRepository
    {
        Task<List<FinanceCategory>> GetCategoriesAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);
        Task<FinanceCategory> CreateCategoryAsync(LoggingProperties loggingProperties, FinanceCategory category, CancellationToken cancellationToken = default);
        Task<bool> DeleteCategoryAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);
    }
}
