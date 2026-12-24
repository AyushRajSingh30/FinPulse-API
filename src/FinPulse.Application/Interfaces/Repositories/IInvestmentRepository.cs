using FinPulse.Application.DTOs.Common;
using FinPulse.Domain.Entities;

namespace FinPulse.Application.Interfaces.Repositories
{
    public interface IInvestmentRepository
    {
        Task<Investment> CreateInvestmentAsync(LoggingProperties loggingProperties, Investment investment, CancellationToken cancellationToken = default);
        Task<Investment?> GetInvestmentByIdAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);
        Task<List<Investment>> GetInvestmentsByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);
        Task<Investment?> UpdateInvestmentAsync(LoggingProperties loggingProperties, Investment investment, CancellationToken cancellationToken = default);
        Task<bool> DeleteInvestmentAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);
        Task<List<Investment>> GetActiveInvestmentsForAutomationAsync(CancellationToken cancellationToken = default);
    }
}
