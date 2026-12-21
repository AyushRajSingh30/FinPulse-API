using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.ResponseDto;
using FinPulse.Application.Interfaces.Repositories;
using FinPulse.Application.Interfaces.Services;
using FinPulse.Application.Logging;
using FinPulse.Domain.Common;
using FinPulse.Domain.Entities;
using FinPulse.Domain.Enums;

namespace FinPulse.Infrastructure.Repositories
{
    using ILogger = Serilog.ILogger;

    public class FinanceAnalyticsRepository : BaseRepository<FinanceTransaction>, IFinanceAnalyticsRepository
    {
        public override string DbCollectionName => Constants.Collection.FinanceTransactions;
        private readonly ILogger _logger;

        public FinanceAnalyticsRepository(ILoggerProvider logger, IConfiguration configuration, IMongoClient client)
            : base(configuration, client)
        {
            _logger = logger.GetLogger<FinanceAnalyticsRepository>();
        }

        public async Task<(decimal Income, decimal Expenses, decimal Investments, decimal Transfers)> GetPeriodTotalsAsync(
            LoggingProperties loggingProperties,
            string userId,
            DateTime startDate,
            DateTime endDate,
            CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetPeriodTotalsAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Finance.BuildTransactionDateRangeFilter(userId, startDate, endDate);
                var grouped = await Collection.Aggregate()
                    .Match(filter)
                    .Group(t => t.TransactionType, g => new { TransactionType = g.Key, Total = g.Sum(x => x.Amount) })
                    .ToListAsync(cancellationToken);

                decimal income = 0;
                decimal expenses = 0;
                decimal investments = 0;
                decimal transfers = 0;

                foreach (var t in grouped)
                {
                    switch (t.TransactionType)
                    {
                        case FinanceTransactionType.Income:
                            income = t.Total;
                            break;
                        case FinanceTransactionType.Expense:
                            expenses = t.Total;
                            break;
                        case FinanceTransactionType.Investment:
                            investments = t.Total;
                            break;
                        case FinanceTransactionType.Transfer:
                            transfers = t.Total;
                            break;
                        case FinanceTransactionType.CreditCardPayment:
                            break;
                    }
                }

                return (income, expenses, investments, transfers);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetPeriodTotalsAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetPeriodTotalsAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<List<CategorySummaryItem>> GetCategoryBreakdownAsync(
            LoggingProperties loggingProperties,
            string userId,
            DateTime startDate,
            DateTime endDate,
            FinanceTransactionType? type = null,
            CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetCategoryBreakdownAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Finance.BuildCategoryBreakdownFilter(userId, startDate, endDate, type);
                var transactions = await Collection.Find(filter)
                    .Project(t => new { t.Category, t.SubCategory, t.Amount })
                    .ToListAsync(cancellationToken);

                var totalAmount = transactions.Sum(t => t.Amount);

                return transactions
                    .GroupBy(t => t.Category)
                    .Select(g =>
                    {
                        var catTotal = g.Sum(x => x.Amount);
                        var subCats = g
                            .GroupBy(x => string.IsNullOrWhiteSpace(x.SubCategory) ? "General" : x.SubCategory)
                            .Select(sg => new SubCategorySummaryItem
                            {
                                SubCategory = sg.Key,
                                Amount = sg.Sum(y => y.Amount),
                                TransactionCount = sg.Count()
                            })
                            .OrderByDescending(sg => sg.Amount)
                            .ToList();

                        return new CategorySummaryItem
                        {
                            Category = g.Key,
                            Amount = catTotal,
                            Percentage = totalAmount > 0 ? Math.Round((catTotal / totalAmount) * 100, 2) : 0,
                            TransactionCount = g.Count(),
                            SubCategories = subCats
                        };
                    })
                    .OrderByDescending(c => c.Amount)
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetCategoryBreakdownAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetCategoryBreakdownAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<List<PaymentMethodSummaryItem>> GetPaymentMethodBreakdownAsync(
            LoggingProperties loggingProperties,
            string userId,
            DateTime startDate,
            DateTime endDate,
            CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetPaymentMethodBreakdownAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Finance.BuildPaymentMethodBreakdownFilter(userId, startDate, endDate);
                var transactions = await Collection.Find(filter)
                    .Project(t => new { t.PaymentMethod, t.Amount })
                    .ToListAsync(cancellationToken);

                var totalExpense = transactions.Sum(t => t.Amount);

                return transactions
                    .GroupBy(t => t.PaymentMethod)
                    .Select(g =>
                    {
                        var methodTotal = g.Sum(x => x.Amount);
                        return new PaymentMethodSummaryItem
                        {
                            PaymentMethod = g.Key,
                            MethodName = g.Key switch
                            {
                                PaymentMethod.Cash => "Cash",
                                PaymentMethod.UPI => "UPI",
                                PaymentMethod.CreditCard => "Credit Card",
                                PaymentMethod.DebitCard => "Debit Card",
                                PaymentMethod.BankTransfer => "Bank Transfer",
                                _ => "Other"
                            },
                            Amount = methodTotal,
                            Percentage = totalExpense > 0 ? Math.Round((methodTotal / totalExpense) * 100, 2) : 0,
                            TransactionCount = g.Count()
                        };
                    })
                    .OrderByDescending(m => m.Amount)
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetPaymentMethodBreakdownAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetPaymentMethodBreakdownAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<List<MonthTrendItem>> GetMonthlyTrendAsync(LoggingProperties loggingProperties, string userId, int year, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetMonthlyTrendAsync), watch.ElapsedMilliseconds);
                var startDate = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                var endDate = new DateTime(year, 12, 31, 23, 59, 59, DateTimeKind.Utc);

                var filter = Filter.Finance.BuildTransactionDateRangeFilter(userId, startDate, endDate);
                var transactions = await Collection.Find(filter)
                    .Project(t => new { t.TransactionDate, t.TransactionType, t.Amount })
                    .ToListAsync(cancellationToken);

                var byMonth = transactions
                    .GroupBy(t => t.TransactionDate.Month)
                    .ToDictionary(g => g.Key, g => g.ToList());

                var months = new List<MonthTrendItem>(12);
                string[] monthNames = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };

                for (int m = 1; m <= 12; m++)
                {
                    byMonth.TryGetValue(m, out var monthTxs);
                    var income = monthTxs?.Where(t => t.TransactionType == FinanceTransactionType.Income).Sum(t => t.Amount) ?? 0m;
                    var expenses = monthTxs?.Where(t => t.TransactionType == FinanceTransactionType.Expense).Sum(t => t.Amount) ?? 0m;
                    var investments = monthTxs?.Where(t => t.TransactionType == FinanceTransactionType.Investment).Sum(t => t.Amount) ?? 0m;

                    months.Add(new MonthTrendItem
                    {
                        Month = m,
                        Year = year,
                        MonthName = monthNames[m - 1],
                        Income = income,
                        Expenses = expenses,
                        Investments = investments,
                        NetRemaining = income - expenses - investments
                    });
                }

                return months;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetMonthlyTrendAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetMonthlyTrendAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<List<DailyTrendItem>> GetDailyTrendAsync(LoggingProperties loggingProperties, string userId, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetDailyTrendAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Finance.BuildTransactionDateRangeFilter(userId, startDate, endDate);
                var transactions = await Collection.Find(filter)
                    .Project(t => new { t.TransactionDate, t.TransactionType, t.Amount })
                    .ToListAsync(cancellationToken);

                var byDay = transactions
                    .GroupBy(t => t.TransactionDate.Date)
                    .ToDictionary(g => g.Key, g => g.ToList());

                var days = (endDate.Date - startDate.Date).Days + 1;
                var totalDays = Math.Min(days, 31);
                var result = new List<DailyTrendItem>(Math.Max(0, totalDays));

                for (int i = 0; i < totalDays; i++)
                {
                    var currentDay = startDate.Date.AddDays(i);
                    byDay.TryGetValue(currentDay, out var dayTxs);

                    result.Add(new DailyTrendItem
                    {
                        Date = currentDay.ToString("dd MMM"),
                        Expenses = dayTxs?.Where(t => t.TransactionType == FinanceTransactionType.Expense).Sum(t => t.Amount) ?? 0m,
                        Income = dayTxs?.Where(t => t.TransactionType == FinanceTransactionType.Income).Sum(t => t.Amount) ?? 0m
                    });
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetDailyTrendAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetDailyTrendAsync), watch.ElapsedMilliseconds);
            }
        }
    }
}
