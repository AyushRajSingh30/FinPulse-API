using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Domain.Entities;
using taskmanager.Domain.Enums;

namespace taskmanager.Application.Interfaces.Repositories
{
    public interface IFinanceRepository
    {
        // Transactions
        Task<FinanceTransaction> CreateTransactionAsync(LoggingProperties loggingProperties, FinanceTransaction transaction, CancellationToken cancellationToken = default);
        Task<FinanceTransaction?> GetTransactionByIdAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);
        Task<(List<FinanceTransaction> Items, long TotalCount)> GetTransactionsPagedAsync(LoggingProperties loggingProperties, string userId, FinanceTransactionFilterDto filter, CancellationToken cancellationToken = default);
        Task<FinanceTransaction?> UpdateTransactionAsync(LoggingProperties loggingProperties, FinanceTransaction transaction, CancellationToken cancellationToken = default);
        Task<bool> DeleteTransactionAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);
        Task<List<FinanceTransaction>> GetAllTransactionsForExportAsync(LoggingProperties loggingProperties, string userId, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);

        // Credit Cards
        Task<CreditCard> CreateCreditCardAsync(LoggingProperties loggingProperties, CreditCard card, CancellationToken cancellationToken = default);
        Task<CreditCard?> GetCreditCardByIdAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);
        Task<List<CreditCard>> GetCreditCardsByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);
        Task<CreditCard?> UpdateCreditCardAsync(LoggingProperties loggingProperties, CreditCard card, CancellationToken cancellationToken = default);
        Task<bool> DeleteCreditCardAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);
        Task<decimal> GetCreditCardOutstandingAsync(LoggingProperties loggingProperties, string cardId, string userId, CancellationToken cancellationToken = default);

        // Categories
        Task<List<FinanceCategory>> GetCategoriesAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);
        Task<FinanceCategory> CreateCategoryAsync(LoggingProperties loggingProperties, FinanceCategory category, CancellationToken cancellationToken = default);
        Task<bool> DeleteCategoryAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);

        // Budgets
        Task<List<FinanceBudget>> GetBudgetsAsync(LoggingProperties loggingProperties, string userId, int month, int year, CancellationToken cancellationToken = default);
        Task<FinanceBudget> CreateOrUpdateBudgetAsync(LoggingProperties loggingProperties, FinanceBudget budget, CancellationToken cancellationToken = default);
        Task<bool> DeleteBudgetAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);

        // Recurring
        Task<List<RecurringTransaction>> GetRecurringAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);
        Task<RecurringTransaction> CreateRecurringAsync(LoggingProperties loggingProperties, RecurringTransaction recurring, CancellationToken cancellationToken = default);
        Task<bool> DeleteRecurringAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);

        // Aggregation Queries
        Task<(decimal Income, decimal Expenses, decimal Investments, decimal Transfers)> GetPeriodTotalsAsync(LoggingProperties loggingProperties, string userId, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
        Task<List<CategorySummaryItem>> GetCategoryBreakdownAsync(LoggingProperties loggingProperties, string userId, DateTime startDate, DateTime endDate, FinanceTransactionType? type = null, CancellationToken cancellationToken = default);
        Task<List<PaymentMethodSummaryItem>> GetPaymentMethodBreakdownAsync(LoggingProperties loggingProperties, string userId, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
        Task<List<MonthTrendItem>> GetMonthlyTrendAsync(LoggingProperties loggingProperties, string userId, int year, CancellationToken cancellationToken = default);
        Task<List<DailyTrendItem>> GetDailyTrendAsync(LoggingProperties loggingProperties, string userId, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
        Task<decimal> GetCategorySpentAsync(LoggingProperties loggingProperties, string userId, string category, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
    }
}
