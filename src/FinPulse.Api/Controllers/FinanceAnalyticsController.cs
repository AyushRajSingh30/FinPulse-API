using System.Net;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using FinPulse.Api.Authorization.Attributes;
using FinPulse.Application.Interfaces.Services;
using FinPulse.Domain.Common;

namespace FinPulse.Api.Controllers
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = FinPulse.Application.Interfaces.Services.ILoggerProvider;

    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/v{version:apiVersion}/Finance")]
    [Authorize]
    public class FinanceAnalyticsController : BaseController
    {
        private readonly IFinanceAnalyticsService _analyticsService;
        private readonly ILogger _logger;

        public FinanceAnalyticsController(ILoggerProvider loggerHelper, IFinanceAnalyticsService analyticsService)
        {
            _analyticsService = analyticsService;
            _logger = loggerHelper.GetLogger<FinanceAnalyticsController>();
        }

        [HttpGet("dashboard")]
        public Task<IActionResult> GetDashboard([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(GetDashboard),
                new { startDate, endDate },
                HttpStatusCode.OK,
                AppMessage.FinanceDashboardAnalyticsSuccess,
                lp => _analyticsService.GetDashboardAsync(lp, startDate, endDate, cancellationToken));

        [HttpGet("monthly-summary")]
        public Task<IActionResult> GetMonthlySummary([FromQuery] int? month, [FromQuery] int? year, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            var targetMonth = month ?? now.Month;
            var targetYear = year ?? now.Year;

            return ExecuteAsync(
                _logger,
                nameof(GetMonthlySummary),
                new { month = targetMonth, year = targetYear },
                HttpStatusCode.OK,
                AppMessage.FinanceMonthlySummarySuccess,
                lp => _analyticsService.GetMonthlySummaryAsync(lp, targetMonth, targetYear, cancellationToken));
        }

        [HttpGet("yearly-summary")]
        public Task<IActionResult> GetYearlySummary([FromQuery] int? year, CancellationToken cancellationToken)
        {
            var targetYear = year ?? DateTime.UtcNow.Year;

            return ExecuteAsync(
                _logger,
                nameof(GetYearlySummary),
                new { year = targetYear },
                HttpStatusCode.OK,
                AppMessage.FinanceYearlySummarySuccess,
                lp => _analyticsService.GetYearlySummaryAsync(lp, targetYear, cancellationToken));
        }

        [HttpGet("category-summary")]
        public Task<IActionResult> GetCategorySummary([FromQuery] int? month, [FromQuery] int? year, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(GetCategorySummary),
                new { month, year },
                HttpStatusCode.OK,
                AppMessage.FinanceCategorySummarySuccess,
                lp => _analyticsService.GetCategorySummaryAsync(lp, month, year, cancellationToken));

        [HttpGet("payment-method-summary")]
        public Task<IActionResult> GetPaymentMethodSummary([FromQuery] int? month, [FromQuery] int? year, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(GetPaymentMethodSummary),
                new { month, year },
                HttpStatusCode.OK,
                AppMessage.FinancePaymentMethodSummarySuccess,
                lp => _analyticsService.GetPaymentMethodSummaryAsync(lp, month, year, cancellationToken));
    }
}
