using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.ResponseDto;

namespace FinPulse.Application.Interfaces.Services
{
    public interface IFinanceAnalyticsService
    {
        Task<FinanceDashboardDto> GetDashboardAsync(LoggingProperties loggingProperties, DateTime? startDate, DateTime? endDate, CancellationToken cancellationToken = default);
        Task<FinanceMonthlySummaryDto> GetMonthlySummaryAsync(LoggingProperties loggingProperties, int month, int year, CancellationToken cancellationToken = default);
        Task<FinanceYearlySummaryDto> GetYearlySummaryAsync(LoggingProperties loggingProperties, int year, CancellationToken cancellationToken = default);
        Task<List<CategorySummaryItem>> GetCategorySummaryAsync(LoggingProperties loggingProperties, int? month, int? year, CancellationToken cancellationToken = default);
        Task<List<PaymentMethodSummaryItem>> GetPaymentMethodSummaryAsync(LoggingProperties loggingProperties, int? month, int? year, CancellationToken cancellationToken = default);
    }
}
