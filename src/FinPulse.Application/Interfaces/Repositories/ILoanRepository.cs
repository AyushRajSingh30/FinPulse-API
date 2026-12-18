using FinPulse.Application.DTOs.Common;
using FinPulse.Domain.Entities;

namespace FinPulse.Application.Interfaces.Repositories
{
    public interface ILoanRepository
    {
        Task<Loan> CreateLoanAsync(LoggingProperties loggingProperties, Loan loan, CancellationToken cancellationToken = default);
        Task<Loan?> GetLoanByIdAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);
        Task<List<Loan>> GetLoansByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);
        Task<Loan?> UpdateLoanAsync(LoggingProperties loggingProperties, Loan loan, CancellationToken cancellationToken = default);
        Task<bool> DeleteLoanAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);

        Task<LoanTransaction> CreateLoanTransactionAsync(LoggingProperties loggingProperties, LoanTransaction tx, CancellationToken cancellationToken = default);
        Task<List<LoanTransaction>> GetLoanTransactionsAsync(LoggingProperties loggingProperties, string loanId, string userId, CancellationToken cancellationToken = default);
        Task<List<LoanTransaction>> GetAllLoanTransactionsByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);
    }
}
