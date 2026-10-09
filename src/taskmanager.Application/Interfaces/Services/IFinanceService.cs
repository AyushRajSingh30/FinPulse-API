using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;

namespace taskmanager.Application.Interfaces.Services
{
    public interface IFinanceService
    {
        // Transactions
        Task<FinanceTransactionResponseDto> CreateTransactionAsync(LoggingProperties loggingProperties, FinanceTransactionCreateDto dto, CancellationToken cancellationToken = default);
        Task<FinanceTransactionResponseDto> GetTransactionByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
        Task<FinanceTransactionsPagedDto> GetTransactionsPagedAsync(LoggingProperties loggingProperties, FinanceTransactionFilterDto filter, CancellationToken cancellationToken = default);
        Task<FinanceTransactionResponseDto> UpdateTransactionAsync(LoggingProperties loggingProperties, string id, FinanceTransactionUpdateDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteTransactionAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
        Task<byte[]> ExportTransactionsCsvAsync(LoggingProperties loggingProperties, DateTime? startDate, DateTime? endDate, CancellationToken cancellationToken = default);

        // Credit Cards
        Task<CreditCardResponseDto> CreateCreditCardAsync(LoggingProperties loggingProperties, CreditCardCreateDto dto, CancellationToken cancellationToken = default);
        Task<List<CreditCardResponseDto>> GetCreditCardsAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default);
        Task<CreditCardResponseDto> GetCreditCardByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
        Task<CreditCardResponseDto> UpdateCreditCardAsync(LoggingProperties loggingProperties, string id, CreditCardUpdateDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteCreditCardAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        // Categories
        Task<List<FinanceCategoryResponseDto>> GetCategoriesAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default);
        Task<FinanceCategoryResponseDto> CreateCategoryAsync(LoggingProperties loggingProperties, FinanceCategoryCreateDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteCategoryAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        // Budgets
        Task<List<FinanceBudgetStatusDto>> GetBudgetsAsync(LoggingProperties loggingProperties, int? month, int? year, CancellationToken cancellationToken = default);
        Task<FinanceBudgetStatusDto> SetBudgetAsync(LoggingProperties loggingProperties, FinanceBudgetCreateDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteBudgetAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        // Recurring
        Task<List<RecurringTransactionResponseDto>> GetRecurringTransactionsAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default);
        Task<RecurringTransactionResponseDto> CreateRecurringTransactionAsync(LoggingProperties loggingProperties, RecurringTransactionCreateDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteRecurringTransactionAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        // Analytics & Dashboards
        Task<FinanceDashboardDto> GetDashboardAsync(LoggingProperties loggingProperties, DateTime? startDate, DateTime? endDate, CancellationToken cancellationToken = default);
        Task<FinanceMonthlySummaryDto> GetMonthlySummaryAsync(LoggingProperties loggingProperties, int month, int year, CancellationToken cancellationToken = default);
        Task<FinanceYearlySummaryDto> GetYearlySummaryAsync(LoggingProperties loggingProperties, int year, CancellationToken cancellationToken = default);
        Task<List<CategorySummaryItem>> GetCategorySummaryAsync(LoggingProperties loggingProperties, int? month, int? year, CancellationToken cancellationToken = default);
        Task<List<PaymentMethodSummaryItem>> GetPaymentMethodSummaryAsync(LoggingProperties loggingProperties, int? month, int? year, CancellationToken cancellationToken = default);
    }
}
