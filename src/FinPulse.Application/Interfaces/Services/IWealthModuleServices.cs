using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.DTOs.ResponseDto;

namespace FinPulse.Application.Interfaces.Services
{
    public interface ILoanService
    {
        Task<LoanDashboardDto> GetLoanDashboardAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default);
        Task<LoanResponseDto> CreateLoanAsync(LoggingProperties loggingProperties, LoanCreateDto dto, CancellationToken cancellationToken = default);
        Task<LoanResponseDto> UpdateLoanAsync(LoggingProperties loggingProperties, string id, LoanUpdateDto dto, CancellationToken cancellationToken = default);
        Task<LoanResponseDto> CloseLoanAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
        Task<LoanResponseDto> ReopenLoanAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
        Task<bool> DeleteLoanAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
        Task<List<LoanTransactionResponseDto>> GetLoanTransactionsAsync(LoggingProperties loggingProperties, string loanId, CancellationToken cancellationToken = default);
        Task<List<LoanTransactionResponseDto>> GetAllLoanTransactionsAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default);
        Task<LoanTransactionResponseDto> RecordLoanTransactionAsync(LoggingProperties loggingProperties, LoanTransactionCreateDto dto, CancellationToken cancellationToken = default);
        Task<DebtPayoffPlanDto> GetDebtPayoffPlanAsync(LoggingProperties loggingProperties, decimal extraMonthlyPayment, string strategy, CancellationToken cancellationToken = default);
    }

    public interface IWealthService
    {
        Task<WealthDashboardDto> GetWealthDashboardAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default);
        Task<InvestmentResponseDto> CreateInvestmentAsync(LoggingProperties loggingProperties, InvestmentCreateDto dto, CancellationToken cancellationToken = default);
        Task<InvestmentResponseDto> UpdateInvestmentAsync(LoggingProperties loggingProperties, string id, InvestmentUpdateDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteInvestmentAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
        Task<FinancialGoalResponseDto> CreateGoalAsync(LoggingProperties loggingProperties, FinancialGoalCreateDto dto, CancellationToken cancellationToken = default);
        Task<FinancialGoalResponseDto> UpdateGoalAsync(LoggingProperties loggingProperties, string id, FinancialGoalUpdateDto dto, CancellationToken cancellationToken = default);
        Task<FinancialGoalResponseDto> CloseGoalAsync(LoggingProperties loggingProperties, string id, FinancialGoalCloseDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteGoalAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
        Task<List<GoalCategoryResponseDto>> GetGoalCategoriesAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default);
        Task<GoalCategoryResponseDto> CreateGoalCategoryAsync(LoggingProperties loggingProperties, GoalCategoryCreateDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteGoalCategoryAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
        Task<List<InvestmentTransactionResponseDto>> GetInvestmentTransactionsAsync(LoggingProperties loggingProperties, string investmentId, CancellationToken cancellationToken = default);
        Task<InvestmentTransactionResponseDto> RecordInvestmentTransactionAsync(LoggingProperties loggingProperties, InvestmentTransactionCreateDto dto, CancellationToken cancellationToken = default);
    }

    public interface IOverviewService
    {
        Task<OverviewDashboardDto> GetOverviewDashboardAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default);
        Task<NetWorthSnapshotDto> CaptureNetWorthSnapshotAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default);
    }
}
