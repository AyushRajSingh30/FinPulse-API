using System.Diagnostics;
using System.Text;
using AutoMapper;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using taskmanager.Domain.Entities;
using taskmanager.Domain.Enums;
using taskmanager.Domain.Exceptions;

namespace taskmanager.Application.Services
{
    using ILogger = Serilog.ILogger;

    public class FinanceService : IFinanceService
    {
        private readonly IFinanceRepository _financeRepository;
        private readonly IMapper _mapper;
        private readonly ILogger _logger;

        public FinanceService(
            IFinanceRepository financeRepository,
            IMapper mapper,
            ILoggerProvider loggerProvider)
        {
            _financeRepository = financeRepository;
            _mapper = mapper;
            _logger = loggerProvider.GetLogger<FinanceService>();
        }

        #region Transactions

        public async Task<FinanceTransactionResponseDto> CreateTransactionAsync(
            LoggingProperties loggingProperties,
            FinanceTransactionCreateDto dto,
            CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(CreateTransactionAsync), watch.ElapsedMilliseconds);

                if (string.IsNullOrWhiteSpace(loggingProperties.UserID))
                {
                    throw AppException.Unauthorized(AppMessage.UserIdentityRequired);
                }

                if (dto.Amount <= 0)
                {
                    throw AppException.BadRequest(AppMessage.AmountMustBePositive);
                }

                if (dto.PaymentMethod == PaymentMethod.CreditCard && string.IsNullOrWhiteSpace(dto.CreditCardId))
                {
                    throw AppException.BadRequest(AppMessage.CreditCardRequiredForPaymentMethod);
                }

                // If CreditCardId is given, verify ownership
                string? creditCardName = null;
                if (!string.IsNullOrWhiteSpace(dto.CreditCardId))
                {
                    var card = await _financeRepository.GetCreditCardByIdAsync(loggingProperties, dto.CreditCardId, loggingProperties.UserID, cancellationToken);
                    if (card == null)
                    {
                        throw AppException.NotFound(AppMessage.SelectedCreditCardNotFound);
                    }
                    creditCardName = $"{card.BankName} - {card.CardName}";
                }

                var tx = _mapper.Map<FinanceTransaction>(dto);
                tx.UserId = loggingProperties.UserID;
                tx.CreatedBy = loggingProperties.UserID;
                tx.ModifiedBy = loggingProperties.UserID;
                tx.CreatedOn = DateTime.UtcNow;
                tx.ModifiedOn = DateTime.UtcNow;
                tx.TransactionDate = dto.TransactionDate ?? DateTime.UtcNow;

                var created = await _financeRepository.CreateTransactionAsync(loggingProperties, tx, cancellationToken);
                var response = _mapper.Map<FinanceTransactionResponseDto>(created);
                response.CreditCardName = creditCardName;

                return response;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(CreateTransactionAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<FinanceTransactionResponseDto> GetTransactionByIdAsync(
            LoggingProperties loggingProperties,
            string id,
            CancellationToken cancellationToken = default)
        {
            var tx = await _financeRepository.GetTransactionByIdAsync(loggingProperties, id, loggingProperties.UserID, cancellationToken);
            if (tx == null)
            {
                throw AppException.NotFound(string.Format(AppMessage.TransactionNotFoundFormat, id));
            }

            var response = _mapper.Map<FinanceTransactionResponseDto>(tx);
            if (!string.IsNullOrWhiteSpace(tx.CreditCardId))
            {
                var card = await _financeRepository.GetCreditCardByIdAsync(loggingProperties, tx.CreditCardId, loggingProperties.UserID, cancellationToken);
                if (card != null)
                {
                    response.CreditCardName = $"{card.BankName} - {card.CardName}";
                }
            }
            return response;
        }

        public async Task<FinanceTransactionsPagedDto> GetTransactionsPagedAsync(
            LoggingProperties loggingProperties,
            FinanceTransactionFilterDto filter,
            CancellationToken cancellationToken = default)
        {
            var (items, totalCount) = await _financeRepository.GetTransactionsPagedAsync(loggingProperties, loggingProperties.UserID, filter, cancellationToken);

            var userCards = await _financeRepository.GetCreditCardsByUserIdAsync(loggingProperties, loggingProperties.UserID, cancellationToken);
            var cardMap = userCards.ToDictionary(c => c.Id, c => $"{c.BankName} - {c.CardName}");

            var dtos = items.Select(tx =>
            {
                var dto = _mapper.Map<FinanceTransactionResponseDto>(tx);
                if (!string.IsNullOrWhiteSpace(tx.CreditCardId) && cardMap.TryGetValue(tx.CreditCardId, out var name))
                {
                    dto.CreditCardName = name;
                }
                return dto;
            }).ToList();

            return new FinanceTransactionsPagedDto
            {
                Items = dtos,
                TotalCount = totalCount,
                PageNumber = filter.PageNumber,
                PageSize = filter.PageSize
            };
        }

        public async Task<FinanceTransactionResponseDto> UpdateTransactionAsync(
            LoggingProperties loggingProperties,
            string id,
            FinanceTransactionUpdateDto dto,
            CancellationToken cancellationToken = default)
        {
            var existing = await _financeRepository.GetTransactionByIdAsync(loggingProperties, id, loggingProperties.UserID, cancellationToken);
            if (existing == null)
            {
                throw AppException.NotFound(string.Format(AppMessage.TransactionNotFoundFormat, id));
            }

            if (dto.PaymentMethod == PaymentMethod.CreditCard && string.IsNullOrWhiteSpace(dto.CreditCardId))
            {
                throw AppException.BadRequest(AppMessage.CreditCardRequiredForPaymentMethod);
            }

            string? creditCardName = null;
            if (!string.IsNullOrWhiteSpace(dto.CreditCardId))
            {
                var card = await _financeRepository.GetCreditCardByIdAsync(loggingProperties, dto.CreditCardId, loggingProperties.UserID, cancellationToken);
                if (card == null)
                {
                    throw AppException.NotFound(AppMessage.SelectedCreditCardNotFound);
                }
                creditCardName = $"{card.BankName} - {card.CardName}";
            }

            existing.Amount = dto.Amount;
            existing.TransactionType = dto.TransactionType;
            existing.Category = dto.Category;
            existing.SubCategory = dto.SubCategory;
            existing.PaymentMethod = dto.PaymentMethod;
            existing.CreditCardId = dto.CreditCardId;
            existing.Description = dto.Description;
            if (dto.TransactionDate.HasValue)
            {
                existing.TransactionDate = dto.TransactionDate.Value;
            }
            existing.ModifiedOn = DateTime.UtcNow;
            existing.ModifiedBy = loggingProperties.UserID;

            var updated = await _financeRepository.UpdateTransactionAsync(loggingProperties, existing, cancellationToken);
            var response = _mapper.Map<FinanceTransactionResponseDto>(updated);
            response.CreditCardName = creditCardName;
            return response;
        }

        public async Task<bool> DeleteTransactionAsync(
            LoggingProperties loggingProperties,
            string id,
            CancellationToken cancellationToken = default)
        {
            var deleted = await _financeRepository.DeleteTransactionAsync(loggingProperties, id, loggingProperties.UserID, cancellationToken);
            if (!deleted)
            {
                throw AppException.NotFound(string.Format(AppMessage.TransactionNotFoundFormat, id));
            }
            return true;
        }

        public async Task<byte[]> ExportTransactionsCsvAsync(
            LoggingProperties loggingProperties,
            DateTime? startDate,
            DateTime? endDate,
            CancellationToken cancellationToken = default)
        {
            var start = startDate ?? new DateTime(DateTime.UtcNow.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var end = endDate ?? DateTime.UtcNow;

            var transactions = await _financeRepository.GetAllTransactionsForExportAsync(loggingProperties, loggingProperties.UserID, start, end, cancellationToken);

            var sb = new StringBuilder();
            sb.AppendLine("Transaction ID,Date,Type,Category,SubCategory,Amount (INR),Payment Method,Description");

            foreach (var tx in transactions)
            {
                var line = $"\"{tx.Id}\",\"{tx.TransactionDate:yyyy-MM-dd HH:mm}\",\"{tx.TransactionType}\",\"{tx.Category}\",\"{tx.SubCategory ?? ""}\",{tx.Amount:F2},\"{tx.PaymentMethod}\",\"{tx.Description.Replace("\"", "\"\"")}\"";
                sb.AppendLine(line);
            }

            return Encoding.UTF8.GetBytes(sb.ToString());
        }

        #endregion

        #region Credit Cards

        public async Task<CreditCardResponseDto> CreateCreditCardAsync(
            LoggingProperties loggingProperties,
            CreditCardCreateDto dto,
            CancellationToken cancellationToken = default)
        {
            var card = _mapper.Map<CreditCard>(dto);
            card.UserId = loggingProperties.UserID;
            card.CreatedBy = loggingProperties.UserID;
            card.ModifiedBy = loggingProperties.UserID;
            card.CreatedOn = DateTime.UtcNow;
            card.ModifiedOn = DateTime.UtcNow;

            var created = await _financeRepository.CreateCreditCardAsync(loggingProperties, card, cancellationToken);
            var response = _mapper.Map<CreditCardResponseDto>(created);
            response.CurrentOutstanding = 0;
            response.AvailableLimit = created.CreditLimit;
            response.UtilizationPercentage = 0;

            return response;
        }

        public async Task<List<CreditCardResponseDto>> GetCreditCardsAsync(
            LoggingProperties loggingProperties,
            CancellationToken cancellationToken = default)
        {
            var cards = await _financeRepository.GetCreditCardsByUserIdAsync(loggingProperties, loggingProperties.UserID, cancellationToken);
            var result = new List<CreditCardResponseDto>();

            foreach (var card in cards)
            {
                var outstanding = await _financeRepository.GetCreditCardOutstandingAsync(loggingProperties, card.Id, loggingProperties.UserID, cancellationToken);
                var available = Math.Max(0, card.CreditLimit - outstanding);
                var utilization = card.CreditLimit > 0 ? Math.Round((outstanding / card.CreditLimit) * 100, 2) : 0;

                var dto = _mapper.Map<CreditCardResponseDto>(card);
                dto.CurrentOutstanding = outstanding;
                dto.AvailableLimit = available;
                dto.UtilizationPercentage = utilization;

                result.Add(dto);
            }

            return result;
        }

        public async Task<CreditCardResponseDto> GetCreditCardByIdAsync(
            LoggingProperties loggingProperties,
            string id,
            CancellationToken cancellationToken = default)
        {
            var card = await _financeRepository.GetCreditCardByIdAsync(loggingProperties, id, loggingProperties.UserID, cancellationToken);
            if (card == null)
            {
                throw AppException.NotFound(string.Format(AppMessage.CreditCardNotFoundFormat, id));
            }

            var outstanding = await _financeRepository.GetCreditCardOutstandingAsync(loggingProperties, card.Id, loggingProperties.UserID, cancellationToken);
            var available = Math.Max(0, card.CreditLimit - outstanding);
            var utilization = card.CreditLimit > 0 ? Math.Round((outstanding / card.CreditLimit) * 100, 2) : 0;

            var dto = _mapper.Map<CreditCardResponseDto>(card);
            dto.CurrentOutstanding = outstanding;
            dto.AvailableLimit = available;
            dto.UtilizationPercentage = utilization;

            return dto;
        }

        public async Task<CreditCardResponseDto> UpdateCreditCardAsync(
            LoggingProperties loggingProperties,
            string id,
            CreditCardUpdateDto dto,
            CancellationToken cancellationToken = default)
        {
            var card = await _financeRepository.GetCreditCardByIdAsync(loggingProperties, id, loggingProperties.UserID, cancellationToken);
            if (card == null)
            {
                throw AppException.NotFound(string.Format(AppMessage.CreditCardNotFoundFormat, id));
            }

            card.CardName = dto.CardName;
            card.BankName = dto.BankName;
            card.CreditLimit = dto.CreditLimit;
            card.BillingDate = dto.BillingDate;
            card.DueDate = dto.DueDate;
            card.Color = dto.Color;
            card.IsActive = dto.IsActive;
            card.ModifiedOn = DateTime.UtcNow;
            card.ModifiedBy = loggingProperties.UserID;

            var updated = await _financeRepository.UpdateCreditCardAsync(loggingProperties, card, cancellationToken);
            return await GetCreditCardByIdAsync(loggingProperties, id, cancellationToken);
        }

        public async Task<bool> DeleteCreditCardAsync(
            LoggingProperties loggingProperties,
            string id,
            CancellationToken cancellationToken = default)
        {
            var deleted = await _financeRepository.DeleteCreditCardAsync(loggingProperties, id, loggingProperties.UserID, cancellationToken);
            if (!deleted)
            {
                throw AppException.NotFound(string.Format(AppMessage.CreditCardNotFoundFormat, id));
            }
            return true;
        }

        #endregion

        #region Categories

        public async Task<List<FinanceCategoryResponseDto>> GetCategoriesAsync(
            LoggingProperties loggingProperties,
            CancellationToken cancellationToken = default)
        {
            var categories = await _financeRepository.GetCategoriesAsync(loggingProperties, loggingProperties.UserID, cancellationToken);
            return _mapper.Map<List<FinanceCategoryResponseDto>>(categories);
        }

        public async Task<FinanceCategoryResponseDto> CreateCategoryAsync(
            LoggingProperties loggingProperties,
            FinanceCategoryCreateDto dto,
            CancellationToken cancellationToken = default)
        {
            var cat = _mapper.Map<FinanceCategory>(dto);
            cat.UserId = loggingProperties.UserID;
            cat.IsCustom = true;
            cat.CreatedBy = loggingProperties.UserID;
            cat.ModifiedBy = loggingProperties.UserID;
            cat.CreatedOn = DateTime.UtcNow;
            cat.ModifiedOn = DateTime.UtcNow;

            var created = await _financeRepository.CreateCategoryAsync(loggingProperties, cat, cancellationToken);
            return _mapper.Map<FinanceCategoryResponseDto>(created);
        }

        public async Task<bool> DeleteCategoryAsync(
            LoggingProperties loggingProperties,
            string id,
            CancellationToken cancellationToken = default)
        {
            var deleted = await _financeRepository.DeleteCategoryAsync(loggingProperties, id, loggingProperties.UserID, cancellationToken);
            if (!deleted)
            {
                throw AppException.NotFound(AppMessage.CustomCategoryNotFound);
            }
            return true;
        }

        #endregion

        #region Budgets

        public async Task<List<FinanceBudgetStatusDto>> GetBudgetsAsync(
            LoggingProperties loggingProperties,
            int? month,
            int? year,
            CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;
            var targetMonth = month ?? now.Month;
            var targetYear = year ?? now.Year;

            var budgets = await _financeRepository.GetBudgetsAsync(loggingProperties, loggingProperties.UserID, targetMonth, targetYear, cancellationToken);

            var startOfMonth = new DateTime(targetYear, targetMonth, 1, 0, 0, 0, DateTimeKind.Utc);
            var endOfMonth = startOfMonth.AddMonths(1).AddSeconds(-1);

            var result = new List<FinanceBudgetStatusDto>();

            foreach (var b in budgets)
            {
                var spent = await _financeRepository.GetCategorySpentAsync(loggingProperties, loggingProperties.UserID, b.Category, startOfMonth, endOfMonth, cancellationToken);
                var remaining = Math.Max(0, b.MonthlyLimit - spent);
                var pct = b.MonthlyLimit > 0 ? Math.Round((spent / b.MonthlyLimit) * 100, 2) : 0;

                result.Add(new FinanceBudgetStatusDto
                {
                    Id = b.Id,
                    Category = b.Category,
                    MonthlyLimit = b.MonthlyLimit,
                    CurrentSpent = spent,
                    RemainingBudget = remaining,
                    UtilizationPercentage = pct,
                    IsExceeded = spent > b.MonthlyLimit,
                    Month = b.Month,
                    Year = b.Year
                });
            }

            return result;
        }

        public async Task<FinanceBudgetStatusDto> SetBudgetAsync(
            LoggingProperties loggingProperties,
            FinanceBudgetCreateDto dto,
            CancellationToken cancellationToken = default)
        {
            var budget = _mapper.Map<FinanceBudget>(dto);
            budget.UserId = loggingProperties.UserID;
            budget.CreatedBy = loggingProperties.UserID;
            budget.ModifiedBy = loggingProperties.UserID;

            var saved = await _financeRepository.CreateOrUpdateBudgetAsync(loggingProperties, budget, cancellationToken);

            var now = DateTime.UtcNow;
            var targetMonth = saved.Month > 0 ? saved.Month : now.Month;
            var targetYear = saved.Year > 0 ? saved.Year : now.Year;
            var startOfMonth = new DateTime(targetYear, targetMonth, 1, 0, 0, 0, DateTimeKind.Utc);
            var endOfMonth = startOfMonth.AddMonths(1).AddSeconds(-1);

            var spent = await _financeRepository.GetCategorySpentAsync(loggingProperties, loggingProperties.UserID, saved.Category, startOfMonth, endOfMonth, cancellationToken);
            var remaining = Math.Max(0, saved.MonthlyLimit - spent);
            var pct = saved.MonthlyLimit > 0 ? Math.Round((spent / saved.MonthlyLimit) * 100, 2) : 0;

            return new FinanceBudgetStatusDto
            {
                Id = saved.Id,
                Category = saved.Category,
                MonthlyLimit = saved.MonthlyLimit,
                CurrentSpent = spent,
                RemainingBudget = remaining,
                UtilizationPercentage = pct,
                IsExceeded = spent > saved.MonthlyLimit,
                Month = saved.Month,
                Year = saved.Year
            };
        }

        public async Task<bool> DeleteBudgetAsync(
            LoggingProperties loggingProperties,
            string id,
            CancellationToken cancellationToken = default)
        {
            var deleted = await _financeRepository.DeleteBudgetAsync(loggingProperties, id, loggingProperties.UserID, cancellationToken);
            if (!deleted)
            {
                throw AppException.NotFound(string.Format(AppMessage.BudgetNotFoundFormat, id));
            }
            return true;
        }

        #endregion

        #region Recurring

        public async Task<List<RecurringTransactionResponseDto>> GetRecurringTransactionsAsync(
            LoggingProperties loggingProperties,
            CancellationToken cancellationToken = default)
        {
            var items = await _financeRepository.GetRecurringAsync(loggingProperties, loggingProperties.UserID, cancellationToken);
            return _mapper.Map<List<RecurringTransactionResponseDto>>(items);
        }

        public async Task<RecurringTransactionResponseDto> CreateRecurringTransactionAsync(
            LoggingProperties loggingProperties,
            RecurringTransactionCreateDto dto,
            CancellationToken cancellationToken = default)
        {
            var rec = _mapper.Map<RecurringTransaction>(dto);
            rec.UserId = loggingProperties.UserID;
            rec.CreatedBy = loggingProperties.UserID;
            rec.ModifiedBy = loggingProperties.UserID;
            rec.CreatedOn = DateTime.UtcNow;
            rec.ModifiedOn = DateTime.UtcNow;

            var created = await _financeRepository.CreateRecurringAsync(loggingProperties, rec, cancellationToken);
            return _mapper.Map<RecurringTransactionResponseDto>(created);
        }

        public async Task<bool> DeleteRecurringTransactionAsync(
            LoggingProperties loggingProperties,
            string id,
            CancellationToken cancellationToken = default)
        {
            var deleted = await _financeRepository.DeleteRecurringAsync(loggingProperties, id, loggingProperties.UserID, cancellationToken);
            if (!deleted)
            {
                throw AppException.NotFound(string.Format(AppMessage.RecurringTransactionNotFoundFormat, id));
            }
            return true;
        }

        #endregion

        #region Analytics & Dashboards

        public async Task<FinanceDashboardDto> GetDashboardAsync(
            LoggingProperties loggingProperties,
            DateTime? startDate,
            DateTime? endDate,
            CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;
            var start = startDate ?? new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var end = endDate ?? new DateTime(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month), 23, 59, 59, DateTimeKind.Utc);

            // 1. Current Period Totals
            var (income, expenses, investments, transfers) = await _financeRepository.GetPeriodTotalsAsync(loggingProperties, loggingProperties.UserID, start, end, cancellationToken);
            var remaining = income - expenses - investments;
            var savingsRate = income > 0 ? Math.Round((remaining / income) * 100, 2) : 0;

            // 2. Previous Month Comparison
            var prevMonthStart = start.AddMonths(-1);
            var prevMonthEnd = new DateTime(prevMonthStart.Year, prevMonthStart.Month, DateTime.DaysInMonth(prevMonthStart.Year, prevMonthStart.Month), 23, 59, 59, DateTimeKind.Utc);
            var (_, prevExpenses, _, _) = await _financeRepository.GetPeriodTotalsAsync(loggingProperties, loggingProperties.UserID, prevMonthStart, prevMonthEnd, cancellationToken);
            var diffExpenses = expenses - prevExpenses;
            var pctChange = prevExpenses > 0 ? Math.Round((diffExpenses / prevExpenses) * 100, 2) : 0;

            // 3. Category Breakdown (Expenses & Investments)
            var categoryBreakdown = await _financeRepository.GetCategoryBreakdownAsync(loggingProperties, loggingProperties.UserID, start, end, FinanceTransactionType.Expense, cancellationToken);
            var investmentBreakdown = await _financeRepository.GetCategoryBreakdownAsync(loggingProperties, loggingProperties.UserID, start, end, FinanceTransactionType.Investment, cancellationToken);

            // 4. Payment Method Breakdown (Expenses)
            var paymentBreakdown = await _financeRepository.GetPaymentMethodBreakdownAsync(loggingProperties, loggingProperties.UserID, start, end, cancellationToken);

            // 5. Credit Cards Summary
            var cards = await GetCreditCardsAsync(loggingProperties, cancellationToken);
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

            // 6. Monthly Trend (Full year)
            var monthlyTrend = await _financeRepository.GetMonthlyTrendAsync(loggingProperties, loggingProperties.UserID, start.Year, cancellationToken);

            // 7. Daily Trend
            var dailyTrend = await _financeRepository.GetDailyTrendAsync(loggingProperties, loggingProperties.UserID, start, end, cancellationToken);

            // 8. Recent Transactions (last 10)
            var (recentItems, _) = await _financeRepository.GetTransactionsPagedAsync(loggingProperties, loggingProperties.UserID, new FinanceTransactionFilterDto { PageNumber = 1, PageSize = 10 }, cancellationToken);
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

            // 9. Active Budgets
            var budgets = await GetBudgetsAsync(loggingProperties, start.Month, start.Year, cancellationToken);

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
                CategoryBreakdown = categoryBreakdown,
                InvestmentBreakdown = investmentBreakdown,
                PaymentMethodBreakdown = paymentBreakdown,
                CreditCardsSummary = cardsSummary,
                MonthlyTrend = monthlyTrend,
                DailyTrend = dailyTrend,
                RecentTransactions = recentDtos,
                ActiveBudgets = budgets
            };
        }

        public async Task<FinanceMonthlySummaryDto> GetMonthlySummaryAsync(
            LoggingProperties loggingProperties,
            int month,
            int year,
            CancellationToken cancellationToken = default)
        {
            var start = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
            var end = new DateTime(year, month, DateTime.DaysInMonth(year, month), 23, 59, 59, DateTimeKind.Utc);

            var (income, expenses, investments, transfers) = await _financeRepository.GetPeriodTotalsAsync(loggingProperties, loggingProperties.UserID, start, end, cancellationToken);
            var remaining = income - expenses - investments;

            var prevStart = start.AddMonths(-1);
            var prevEnd = new DateTime(prevStart.Year, prevStart.Month, DateTime.DaysInMonth(prevStart.Year, prevStart.Month), 23, 59, 59, DateTimeKind.Utc);
            var (_, prevExpenses, _, _) = await _financeRepository.GetPeriodTotalsAsync(loggingProperties, loggingProperties.UserID, prevStart, prevEnd, cancellationToken);
            var diff = expenses - prevExpenses;
            var pct = prevExpenses > 0 ? Math.Round((diff / prevExpenses) * 100, 2) : 0;

            var categories = await _financeRepository.GetCategoryBreakdownAsync(loggingProperties, loggingProperties.UserID, start, end, FinanceTransactionType.Expense, cancellationToken);
            var paymentMethods = await _financeRepository.GetPaymentMethodBreakdownAsync(loggingProperties, loggingProperties.UserID, start, end, cancellationToken);
            var daily = await _financeRepository.GetDailyTrendAsync(loggingProperties, loggingProperties.UserID, start, end, cancellationToken);

            string[] monthNames = { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };

            return new FinanceMonthlySummaryDto
            {
                Month = month,
                Year = year,
                MonthName = monthNames[month - 1],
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
                CategoryBreakdown = categories,
                PaymentMethodBreakdown = paymentMethods,
                DailyBreakdown = daily
            };
        }

        public async Task<FinanceYearlySummaryDto> GetYearlySummaryAsync(
            LoggingProperties loggingProperties,
            int year,
            CancellationToken cancellationToken = default)
        {
            var start = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var end = new DateTime(year, 12, 31, 23, 59, 59, DateTimeKind.Utc);

            var (income, expenses, investments, _) = await _financeRepository.GetPeriodTotalsAsync(loggingProperties, loggingProperties.UserID, start, end, cancellationToken);
            var remaining = income - expenses - investments;

            var monthly = await _financeRepository.GetMonthlyTrendAsync(loggingProperties, loggingProperties.UserID, year, cancellationToken);
            var topExpenses = await _financeRepository.GetCategoryBreakdownAsync(loggingProperties, loggingProperties.UserID, start, end, FinanceTransactionType.Expense, cancellationToken);
            var topInvestments = await _financeRepository.GetCategoryBreakdownAsync(loggingProperties, loggingProperties.UserID, start, end, FinanceTransactionType.Investment, cancellationToken);

            return new FinanceYearlySummaryDto
            {
                Year = year,
                TotalIncome = income,
                TotalExpenses = expenses,
                TotalInvestments = investments,
                NetRemaining = remaining,
                MonthlyBreakdown = monthly,
                TopExpenseCategories = topExpenses,
                TopInvestmentCategories = topInvestments
            };
        }

        public async Task<List<CategorySummaryItem>> GetCategorySummaryAsync(
            LoggingProperties loggingProperties,
            int? month,
            int? year,
            CancellationToken cancellationToken = default)
        {
            var y = year ?? DateTime.UtcNow.Year;
            DateTime start, end;
            if (month.HasValue && month.Value > 0)
            {
                start = new DateTime(y, month.Value, 1, 0, 0, 0, DateTimeKind.Utc);
                end = new DateTime(y, month.Value, DateTime.DaysInMonth(y, month.Value), 23, 59, 59, DateTimeKind.Utc);
            }
            else
            {
                start = new DateTime(y, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                end = new DateTime(y, 12, 31, 23, 59, 59, DateTimeKind.Utc);
            }

            return await _financeRepository.GetCategoryBreakdownAsync(loggingProperties, loggingProperties.UserID, start, end, null, cancellationToken);
        }

        public async Task<List<PaymentMethodSummaryItem>> GetPaymentMethodSummaryAsync(
            LoggingProperties loggingProperties,
            int? month,
            int? year,
            CancellationToken cancellationToken = default)
        {
            var y = year ?? DateTime.UtcNow.Year;
            DateTime start, end;
            if (month.HasValue && month.Value > 0)
            {
                start = new DateTime(y, month.Value, 1, 0, 0, 0, DateTimeKind.Utc);
                end = new DateTime(y, month.Value, DateTime.DaysInMonth(y, month.Value), 23, 59, 59, DateTimeKind.Utc);
            }
            else
            {
                start = new DateTime(y, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                end = new DateTime(y, 12, 31, 23, 59, 59, DateTimeKind.Utc);
            }

            return await _financeRepository.GetPaymentMethodBreakdownAsync(loggingProperties, loggingProperties.UserID, start, end, cancellationToken);
        }

        #endregion
    }
}
