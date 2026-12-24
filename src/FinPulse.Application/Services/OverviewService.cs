using System.Diagnostics;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.ResponseDto;
using FinPulse.Application.Interfaces.Repositories;
using FinPulse.Application.Interfaces.Services;
using FinPulse.Application.Logging;
using FinPulse.Domain.Common;
using FinPulse.Domain.Entities;
using FinPulse.Domain.Enums;
using FinPulse.Domain.Exceptions;

namespace FinPulse.Application.Services
{
    using ILogger = Serilog.ILogger;

    public class OverviewService : IOverviewService
    {
        private readonly IFinanceAnalyticsRepository _analyticsRepository;
        private readonly INetWorthSnapshotRepository _snapshotRepository;
        private readonly ILoanService _loanService;
        private readonly IWealthService _wealthService;
        private readonly INetWorthCalculationService _netWorthCalc;
        private readonly ILogger? _logger;

        public OverviewService(
            IFinanceAnalyticsRepository analyticsRepository,
            INetWorthSnapshotRepository snapshotRepository,
            ILoanService loanService,
            IWealthService wealthService,
            INetWorthCalculationService netWorthCalc,
            ILoggerProvider? loggerProvider = null)
        {
            _analyticsRepository = analyticsRepository;
            _snapshotRepository = snapshotRepository;
            _loanService = loanService;
            _wealthService = wealthService;
            _netWorthCalc = netWorthCalc;
            _logger = loggerProvider?.GetLogger<OverviewService>();
        }

        public async Task<OverviewDashboardDto> GetOverviewDashboardAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger?.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetOverviewDashboardAsync), watch.ElapsedMilliseconds);
                var userId = EnsureUserId(loggingProperties);
                var now = DateTime.UtcNow;
                var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                var monthEnd = new DateTime(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month), 23, 59, 59, DateTimeKind.Utc);

                var totalsTask = _analyticsRepository.GetPeriodTotalsAsync(loggingProperties, userId, monthStart, monthEnd, cancellationToken);
                var trendTask = _analyticsRepository.GetMonthlyTrendAsync(loggingProperties, userId, now.Year, cancellationToken);
                var snapshotsTask = _snapshotRepository.GetSnapshotsByUserIdAsync(loggingProperties, userId, 12, cancellationToken);
                var loanDashTask = _loanService.GetLoanDashboardAsync(loggingProperties, cancellationToken);
                var wealthDashTask = _wealthService.GetWealthDashboardAsync(loggingProperties, cancellationToken);

                await Task.WhenAll(totalsTask, trendTask, snapshotsTask, loanDashTask, wealthDashTask);

                var (income, expenses, _, _) = totalsTask.Result;
                var loanDash = loanDashTask.Result;
                var wealthDash = wealthDashTask.Result;

                var (totalAssets, verifiedAssets, estimatedAssets, totalLiabilities, netWorth) =
                    _netWorthCalc.CalculateNetWorth(wealthDash.Investments, loanDash.Loans, loanDash.CreditCardOutstanding);

                var runwayMonths = _netWorthCalc.CalculateEmergencyRunwayMonths(wealthDash.Investments, expenses);

                var upcomingLoans = loanDash.Loans
                    .Where(l => l.Status == LoanStatus.Active && l.DueDate.HasValue)
                    .OrderBy(l => l.DueDate)
                    .Take(5)
                    .ToList();

                var upcomingMaturities = wealthDash.Investments
                    .Where(i => i.Status == InvestmentStatus.Active && i.MaturityDate.HasValue && i.MaturityDate.Value >= now.Date)
                    .OrderBy(i => i.MaturityDate)
                    .Take(5)
                    .ToList();

                var history = snapshotsTask.Result.Select(s => new NetWorthSnapshotDto
                {
                    Year = s.Year,
                    Month = s.Month,
                    Label = s.Label,
                    TotalAssets = s.TotalAssets,
                    TotalLiabilities = s.TotalLiabilities,
                    NetWorth = s.NetWorth
                }).ToList();

                // Auto-capture current month snapshot when user has live data and current month is missing
                if ((totalAssets > 0m || totalLiabilities > 0m) &&
                    !history.Any(h => h.Year == now.Year && h.Month == now.Month))
                {
                    var captured = await _snapshotRepository.UpsertMonthlySnapshotAsync(loggingProperties, new NetWorthSnapshot
                    {
                        UserId = loggingProperties.UserID,
                        Year = now.Year,
                        Month = now.Month,
                        Label = now.ToString("MMM yyyy"),
                        TotalAssets = totalAssets,
                        TotalLiabilities = totalLiabilities,
                        NetWorth = netWorth,
                        CapturedAt = now,
                        CreatedBy = loggingProperties.UserID,
                        ModifiedBy = loggingProperties.UserID,
                        CreatedOn = now,
                        ModifiedOn = now
                    }, cancellationToken);

                    history.Add(new NetWorthSnapshotDto
                    {
                        Year = captured.Year,
                        Month = captured.Month,
                        Label = captured.Label,
                        TotalAssets = captured.TotalAssets,
                        TotalLiabilities = captured.TotalLiabilities,
                        NetWorth = captured.NetWorth
                    });
                }

                return new OverviewDashboardDto
                {
                    TotalAssets = totalAssets,
                    VerifiedAssets = verifiedAssets,
                    EstimatedAssets = estimatedAssets,
                    TotalLoanLiabilities = loanDash.TotalOutstanding,
                    CreditCardLiabilities = loanDash.CreditCardOutstanding,
                    TotalLiabilities = totalLiabilities,
                    NetWorth = netWorth,
                    MonthlyIncome = income,
                    MonthlyExpenses = expenses,
                    MonthlySavings = income - expenses,
                    EmergencyFundRunwayMonths = runwayMonths,
                    NetWorthHistory = history,
                    MonthlyTrend = trendTask.Result,
                    InvestmentAllocation = wealthDash.AssetAllocation,
                    UpcomingLoanPayments = upcomingLoans,
                    UpcomingMaturities = upcomingMaturities,
                    GoalProgress = wealthDash.Goals
                };
            }
            catch (Exception ex)
            {
                _logger?.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetOverviewDashboardAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger?.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetOverviewDashboardAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<NetWorthSnapshotDto> CaptureNetWorthSnapshotAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger?.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(CaptureNetWorthSnapshotAsync), watch.ElapsedMilliseconds);
                var overview = await GetOverviewDashboardAsync(loggingProperties, cancellationToken);
                var now = DateTime.UtcNow;

                var saved = await _snapshotRepository.UpsertMonthlySnapshotAsync(loggingProperties, new NetWorthSnapshot
                {
                    UserId = loggingProperties.UserID,
                    Year = now.Year,
                    Month = now.Month,
                    Label = now.ToString("MMM yyyy"),
                    TotalAssets = overview.TotalAssets,
                    TotalLiabilities = overview.TotalLiabilities,
                    NetWorth = overview.NetWorth,
                    CapturedAt = now,
                    CreatedBy = loggingProperties.UserID,
                    ModifiedBy = loggingProperties.UserID,
                    CreatedOn = now,
                    ModifiedOn = now
                }, cancellationToken);

                return new NetWorthSnapshotDto
                {
                    Year = saved.Year,
                    Month = saved.Month,
                    Label = saved.Label,
                    TotalAssets = saved.TotalAssets,
                    TotalLiabilities = saved.TotalLiabilities,
                    NetWorth = saved.NetWorth
                };
            }
            catch (Exception ex)
            {
                _logger?.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(CaptureNetWorthSnapshotAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger?.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(CaptureNetWorthSnapshotAsync), watch.ElapsedMilliseconds);
            }
        }

        private static string EnsureUserId(LoggingProperties loggingProperties)
        {
            if (string.IsNullOrWhiteSpace(loggingProperties.UserID))
                throw AppException.Unauthorized(AppMessage.UserIdentityRequired);
            return loggingProperties.UserID;
        }
    }
}
