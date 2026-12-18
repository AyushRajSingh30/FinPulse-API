using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.ResponseDto;
using FinPulse.Domain.Enums;

namespace FinPulse.Application.Interfaces.Repositories
{
    public interface IFinanceAnalyticsRepository
    {
        Task<(decimal Income, decimal Expenses, decimal Investments, decimal Transfers)> GetPeriodTotalsAsync(LoggingProperties loggingProperties, string userId, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
        Task<List<CategorySummaryItem>> GetCategoryBreakdownAsync(LoggingProperties loggingProperties, string userId, DateTime startDate, DateTime endDate, FinanceTransactionType? type = null, CancellationToken cancellationToken = default);
        Task<List<PaymentMethodSummaryItem>> GetPaymentMethodBreakdownAsync(LoggingProperties loggingProperties, string userId, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
        Task<List<MonthTrendItem>> GetMonthlyTrendAsync(LoggingProperties loggingProperties, string userId, int year, CancellationToken cancellationToken = default);
        Task<List<DailyTrendItem>> GetDailyTrendAsync(LoggingProperties loggingProperties, string userId, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
    }
}
