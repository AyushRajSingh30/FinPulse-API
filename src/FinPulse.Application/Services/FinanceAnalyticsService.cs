using AutoMapper;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.DTOs.ResponseDto;
using FinPulse.Application.Interfaces.Repositories;
using FinPulse.Application.Interfaces.Services;
using FinPulse.Domain.Common;
using FinPulse.Domain.Enums;
using FinPulse.Domain.Exceptions;

namespace FinPulse.Application.Services
{
    public class FinanceAnalyticsService : IFinanceAnalyticsService
    {
        private static readonly string[] FullMonthNames =
        {
            "January", "February", "March", "April", "May", "June",
            "July", "August", "September", "October", "November", "December"
        };

        private readonly IFinanceAnalyticsRepository _analyticsRepository;
        private readonly IFinanceTransactionRepository _transactionRepository;
        private readonly ICreditCardService _creditCardService;
        private readonly IFinanceBudgetService _budgetService;
        private readonly IMapper _mapper;

        public FinanceAnalyticsService(
            IFinanceAnalyticsRepository analyticsRepository,
            IFinanceTransactionRepository transactionRepository,
            ICreditCardService creditCardService,
            IFinanceBudgetService budgetService,
            IMapper mapper)
        {
            _analyticsRepository = analyticsRepository;
            _transactionRepository = transactionRepository;
            _creditCardService = creditCardService;
            _budgetService = budgetService;
            _mapper = mapper;
        }

        public async Task<FinanceDashboardDto> GetDashboardAsync(
            LoggingProperties loggingProperties,
            DateTime? startDate,
            DateTime? endDate,
            CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;
            var start = startDate ?? new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var end = endDate ?? new DateTime(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month), 23, 59, 59, DateTimeKind.Utc);

            var prevMonthStart = start.AddMonths(-1);
            var prevMonthEnd = new DateTime(prevMonthStart.Year, prevMonthStart.Month, DateTime.DaysInMonth(prevMonthStart.Year, prevMonthStart.Month), 23, 59, 59, DateTimeKind.Utc);

            var currentTotalsTask = _analyticsRepository.GetPeriodTotalsAsync(loggingProperties, loggingProperties.UserID, start, end, cancellationToken);
            var prevTotalsTask = _analyticsRepository.GetPeriodTotalsAsync(loggingProperties, loggingProperties.UserID, prevMonthStart, prevMonthEnd, cancellationToken);
            var categoryTask = _analyticsRepository.GetCategoryBreakdownAsync(loggingProperties, loggingProperties.UserID, start, end, FinanceTransactionType.Expense, cancellationToken);
            var investmentTask = _analyticsRepository.GetCategoryBreakdownAsync(loggingProperties, loggingProperties.UserID, start, end, FinanceTransactionType.Investment, cancellationToken);
            var paymentTask = _analyticsRepository.GetPaymentMethodBreakdownAsync(loggingProperties, loggingProperties.UserID, start, end, cancellationToken);
            var cardsTask = _creditCardService.GetCreditCardsAsync(loggingProperties, cancellationToken);
            var monthlyTrendTask = _analyticsRepository.GetMonthlyTrendAsync(loggingProperties, loggingProperties.UserID, start.Year, cancellationToken);
            var dailyTrendTask = _analyticsRepository.GetDailyTrendAsync(loggingProperties, loggingProperties.UserID, start, end, cancellationToken);
            var recentTask = _transactionRepository.GetTransactionsPagedAsync(loggingProperties, loggingProperties.UserID, new FinanceTransactionFilterDto { PageNumber = 1, PageSize = 10 }, cancellationToken);
            var budgetsTask = _budgetService.GetBudgetsAsync(loggingProperties, start.Month, start.Year, cancellationToken);

            await Task.WhenAll(
                currentTotalsTask, prevTotalsTask, categoryTask, investmentTask,
                paymentTask, cardsTask, monthlyTrendTask, dailyTrendTask, recentTask, budgetsTask);

            var (income, expenses, investments, transfers) = currentTotalsTask.Result;
            var remaining = income - expenses - investments;
            var savingsRate = income > 0 ? Math.Round((remaining / income) * 100, 2) : 0;

            var (_, prevExpenses, _, _) = prevTotalsTask.Result;
            var diffExpenses = expenses - prevExpenses;
            var pctChange = prevExpenses > 0 ? Math.Round((diffExpenses / prevExpenses) * 100, 2) : 0;

            var cards = cardsTask.Result;
            var totalLimit = cards.Sum(c => c.CreditLimit);
            var totalOutstanding = cards.Sum(c => c.CurrentOutstanding);
            var totalAvailable = Math.Max(0, totalLimit - totalOutstanding);
            var totalUtilization = totalLimit > 0 ? Math.Round((totalOutstanding / totalLimit) * 100, 2) : 0;

            var cardsSummary = new CreditCardsSummaryDto
            {
                TotalCreditLimit = totalLimit,
                TotalOutstanding = totalOutstanding,
                TotalAvailableLimit = totalAvailable,
                TotalUtilizationPercentage = totalUtilization,
                Cards = cards
            };

            var (recentItems, _) = recentTask.Result;
            var userCards = cards.ToDictionary(c => c.Id, c => $"{c.BankName} - {c.CardName}");
            var recentDtos = recentItems.Select(tx =>
            {
                var dto = _mapper.Map<FinanceTransactionResponseDto>(tx);
                if (!string.IsNullOrWhiteSpace(tx.CreditCardId) && userCards.TryGetValue(tx.CreditCardId, out var name))
                {
                    dto.CreditCardName = name;
                }
                return dto;
            }).ToList();

            return new FinanceDashboardDto
            {
                TotalIncome = income,
                TotalExpenses = expenses,
                TotalInvestments = investments,
                TotalTransfers = transfers,
                NetRemaining = remaining,
                SavingsRatePercentage = savingsRate,
                Comparison = new PreviousMonthComparisonDto
                {
                    PreviousMonthExpenses = prevExpenses,
                    CurrentMonthExpenses = expenses,
                    ExpenseDifference = diffExpenses,
                    PercentageChange = pctChange
                },
                CategoryBreakdown = categoryTask.Result,
                InvestmentBreakdown = investmentTask.Result,
                PaymentMethodBreakdown = paymentTask.Result,
                CreditCardsSummary = cardsSummary,
                MonthlyTrend = monthlyTrendTask.Result,
                DailyTrend = dailyTrendTask.Result,
                RecentTransactions = recentDtos,
                ActiveBudgets = budgetsTask.Result
            };
        }

        public async Task<FinanceMonthlySummaryDto> GetMonthlySummaryAsync(
            LoggingProperties loggingProperties,
            int month,
            int year,
            CancellationToken cancellationToken = default)
        {
            ValidateMonth(month);
            ValidateYear(year);

            var start = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
            var end = new DateTime(year, month, DateTime.DaysInMonth(year, month), 23, 59, 59, DateTimeKind.Utc);
            var prevStart = start.AddMonths(-1);
            var prevEnd = new DateTime(prevStart.Year, prevStart.Month, DateTime.DaysInMonth(prevStart.Year, prevStart.Month), 23, 59, 59, DateTimeKind.Utc);

            var currentTotalsTask = _analyticsRepository.GetPeriodTotalsAsync(loggingProperties, loggingProperties.UserID, start, end, cancellationToken);
            var prevTotalsTask = _analyticsRepository.GetPeriodTotalsAsync(loggingProperties, loggingProperties.UserID, prevStart, prevEnd, cancellationToken);
            var categoriesTask = _analyticsRepository.GetCategoryBreakdownAsync(loggingProperties, loggingProperties.UserID, start, end, FinanceTransactionType.Expense, cancellationToken);
            var paymentMethodsTask = _analyticsRepository.GetPaymentMethodBreakdownAsync(loggingProperties, loggingProperties.UserID, start, end, cancellationToken);
            var dailyTask = _analyticsRepository.GetDailyTrendAsync(loggingProperties, loggingProperties.UserID, start, end, cancellationToken);

            await Task.WhenAll(currentTotalsTask, prevTotalsTask, categoriesTask, paymentMethodsTask, dailyTask);

            var (income, expenses, investments, transfers) = currentTotalsTask.Result;
            var remaining = income - expenses - investments;

            var (_, prevExpenses, _, _) = prevTotalsTask.Result;
            var diff = expenses - prevExpenses;
            var pct = prevExpenses > 0 ? Math.Round((diff / prevExpenses) * 100, 2) : 0;

            return new FinanceMonthlySummaryDto
            {
                Month = month,
                Year = year,
                MonthName = FullMonthNames[month - 1],
                TotalIncome = income,
                TotalExpenses = expenses,
                TotalInvestments = investments,
                TotalTransfers = transfers,
                NetRemaining = remaining,
                Comparison = new PreviousMonthComparisonDto
                {
                    PreviousMonthExpenses = prevExpenses,
                    CurrentMonthExpenses = expenses,
                    ExpenseDifference = diff,
                    PercentageChange = pct
                },
                CategoryBreakdown = categoriesTask.Result,
                PaymentMethodBreakdown = paymentMethodsTask.Result,
                DailyBreakdown = dailyTask.Result
            };
        }

        public async Task<FinanceYearlySummaryDto> GetYearlySummaryAsync(
            LoggingProperties loggingProperties,
            int year,
            CancellationToken cancellationToken = default)
        {
            ValidateYear(year);

            var start = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var end = new DateTime(year, 12, 31, 23, 59, 59, DateTimeKind.Utc);

            var totalsTask = _analyticsRepository.GetPeriodTotalsAsync(loggingProperties, loggingProperties.UserID, start, end, cancellationToken);
            var monthlyTask = _analyticsRepository.GetMonthlyTrendAsync(loggingProperties, loggingProperties.UserID, year, cancellationToken);
            var topExpensesTask = _analyticsRepository.GetCategoryBreakdownAsync(loggingProperties, loggingProperties.UserID, start, end, FinanceTransactionType.Expense, cancellationToken);
            var topInvestmentsTask = _analyticsRepository.GetCategoryBreakdownAsync(loggingProperties, loggingProperties.UserID, start, end, FinanceTransactionType.Investment, cancellationToken);

            await Task.WhenAll(totalsTask, monthlyTask, topExpensesTask, topInvestmentsTask);

            var (income, expenses, investments, _) = totalsTask.Result;

            return new FinanceYearlySummaryDto
            {
                Year = year,
                TotalIncome = income,
                TotalExpenses = expenses,
                TotalInvestments = investments,
                NetRemaining = income - expenses - investments,
                MonthlyBreakdown = monthlyTask.Result,
                TopExpenseCategories = topExpensesTask.Result,
                TopInvestmentCategories = topInvestmentsTask.Result
            };
        }

        public async Task<List<CategorySummaryItem>> GetCategorySummaryAsync(
            LoggingProperties loggingProperties,
            int? month,
            int? year,
            CancellationToken cancellationToken = default)
        {
            var (start, end) = ResolveMonthOrYearRange(month, year);
            return await _analyticsRepository.GetCategoryBreakdownAsync(loggingProperties, loggingProperties.UserID, start, end, null, cancellationToken);
        }

        public async Task<List<PaymentMethodSummaryItem>> GetPaymentMethodSummaryAsync(
            LoggingProperties loggingProperties,
            int? month,
            int? year,
            CancellationToken cancellationToken = default)
        {
            var (start, end) = ResolveMonthOrYearRange(month, year);
            return await _analyticsRepository.GetPaymentMethodBreakdownAsync(loggingProperties, loggingProperties.UserID, start, end, cancellationToken);
        }

        private static (DateTime Start, DateTime End) ResolveMonthOrYearRange(int? month, int? year)
        {
            var y = year ?? DateTime.UtcNow.Year;
            ValidateYear(y);

            if (month.HasValue && month.Value > 0)
            {
                ValidateMonth(month.Value);
                return (
                    new DateTime(y, month.Value, 1, 0, 0, 0, DateTimeKind.Utc),
                    new DateTime(y, month.Value, DateTime.DaysInMonth(y, month.Value), 23, 59, 59, DateTimeKind.Utc)
                );
            }

            return (
                new DateTime(y, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(y, 12, 31, 23, 59, 59, DateTimeKind.Utc)
            );
        }

        private static void ValidateMonth(int month)
        {
            if (month < 1 || month > 12)
            {
                throw AppException.BadRequest(AppMessage.MonthRangeInvalid);
            }
        }

        private static void ValidateYear(int year)
        {
            if (year < 1900 || year > 2100)
            {
                throw AppException.BadRequest(AppMessage.YearRangeInvalid);
            }
        }
    }
}
