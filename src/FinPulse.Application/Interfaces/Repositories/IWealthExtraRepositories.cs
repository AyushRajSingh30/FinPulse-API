using FinPulse.Application.DTOs.Common;
using FinPulse.Domain.Entities;

namespace FinPulse.Application.Interfaces.Repositories
{
    public interface INetWorthSnapshotRepository
    {
        Task<List<NetWorthSnapshot>> GetSnapshotsByUserIdAsync(LoggingProperties loggingProperties, string userId, int months = 12, CancellationToken cancellationToken = default);
        Task<NetWorthSnapshot> UpsertMonthlySnapshotAsync(LoggingProperties loggingProperties, NetWorthSnapshot snapshot, CancellationToken cancellationToken = default);
    }

    public interface IInvestmentTransactionRepository
    {
        Task<InvestmentTransaction> CreateAsync(LoggingProperties loggingProperties, InvestmentTransaction tx, CancellationToken cancellationToken = default);
        Task<List<InvestmentTransaction>> GetByInvestmentIdAsync(LoggingProperties loggingProperties, string investmentId, string userId, CancellationToken cancellationToken = default);
        Task<List<InvestmentTransaction>> GetAllByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);
    }
}
