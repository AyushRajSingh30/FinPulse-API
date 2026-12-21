using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.Interfaces.Repositories;
using FinPulse.Application.Interfaces.Services;
using FinPulse.Application.Logging;
using FinPulse.Domain.Common;
using FinPulse.Domain.Entities;
using FinPulse.Domain.Enums;

namespace FinPulse.Infrastructure.Repositories
{
    using ILogger = Serilog.ILogger;

    public class FinanceTransactionRepository : BaseRepository<FinanceTransaction>, IFinanceTransactionRepository
    {
        public override string DbCollectionName => Constants.Collection.FinanceTransactions;
        private readonly ILogger _logger;

        public FinanceTransactionRepository(ILoggerProvider logger, IConfiguration configuration, IMongoClient client)
            : base(configuration, client)
        {
            _logger = logger.GetLogger<FinanceTransactionRepository>();
            DefineIndexes();
        }

        protected override void DefineIndexes()
        {
            try
            {
                var txIndexKeys = Builders<FinanceTransaction>.IndexKeys;

                Collection.Indexes.CreateOne(new CreateIndexModel<FinanceTransaction>(
                    txIndexKeys.Combine(
                        txIndexKeys.Ascending(t => t.UserId),
                        txIndexKeys.Descending(t => t.TransactionDate)),
                    new CreateIndexOptions { Name = "idx_tx_user_date" }));

                Collection.Indexes.CreateOne(new CreateIndexModel<FinanceTransaction>(
                    txIndexKeys.Combine(
                        txIndexKeys.Ascending(t => t.UserId),
                        txIndexKeys.Ascending(t => t.Category)),
                    new CreateIndexOptions { Name = "idx_tx_user_category" }));

                Collection.Indexes.CreateOne(new CreateIndexModel<FinanceTransaction>(
                    txIndexKeys.Combine(
                        txIndexKeys.Ascending(t => t.UserId),
                        txIndexKeys.Ascending(t => t.TransactionType),
                        txIndexKeys.Descending(t => t.TransactionDate)),
                    new CreateIndexOptions { Name = "idx_tx_user_type_date" }));

                Collection.Indexes.CreateOne(new CreateIndexModel<FinanceTransaction>(
                    txIndexKeys.Combine(
                        txIndexKeys.Ascending(t => t.UserId),
                        txIndexKeys.Ascending(t => t.PaymentMethod)),
                    new CreateIndexOptions { Name = "idx_tx_user_payment_method" }));

                Collection.Indexes.CreateOne(new CreateIndexModel<FinanceTransaction>(
                    txIndexKeys.Combine(
                        txIndexKeys.Ascending(t => t.UserId),
                        txIndexKeys.Ascending(t => t.CreditCardId)),
                    new CreateIndexOptions { Name = "idx_tx_user_card_id" }));
            }
            catch
            {
                // Ignore if index creation fails or index already exists
            }
        }

        public async Task<FinanceTransaction> CreateTransactionAsync(LoggingProperties loggingProperties, FinanceTransaction transaction, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(CreateTransactionAsync), watch.ElapsedMilliseconds);
                await Collection.InsertOneAsync(transaction, cancellationToken: cancellationToken);
                return transaction;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(CreateTransactionAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(CreateTransactionAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<FinanceTransaction?> GetTransactionByIdAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetTransactionByIdAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Finance.BuildTransactionByIdFilter(id, userId);
                return await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetTransactionByIdAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetTransactionByIdAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<(List<FinanceTransaction> Items, long TotalCount)> GetTransactionsPagedAsync(
            LoggingProperties loggingProperties,
            string userId,
            FinanceTransactionFilterDto filter,
            CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetTransactionsPagedAsync), watch.ElapsedMilliseconds);

                var combinedFilter = Filter.Finance.BuildTransactionsPagedFilter(userId, filter);
                var totalCount = await Collection.CountDocumentsAsync(combinedFilter, cancellationToken: cancellationToken);

                var sort = filter.SortBy switch
                {
                    "date_asc" => Builders<FinanceTransaction>.Sort.Ascending(t => t.TransactionDate),
                    "amount_desc" => Builders<FinanceTransaction>.Sort.Descending(t => t.Amount),
                    "amount_asc" => Builders<FinanceTransaction>.Sort.Ascending(t => t.Amount),
                    _ => Builders<FinanceTransaction>.Sort.Descending(t => t.TransactionDate)
                };

                var page = Math.Max(1, filter.PageNumber);
                var size = Math.Max(1, Math.Min(100, filter.PageSize));
                var skip = (page - 1) * size;

                var items = await Collection.Find(combinedFilter)
                    .Sort(sort)
                    .Skip(skip)
                    .Limit(size)
                    .ToListAsync(cancellationToken);

                return (items, totalCount);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetTransactionsPagedAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetTransactionsPagedAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<FinanceTransaction?> UpdateTransactionAsync(LoggingProperties loggingProperties, FinanceTransaction transaction, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(UpdateTransactionAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Finance.BuildTransactionByIdFilter(transaction.Id, transaction.UserId);
                var result = await Collection.ReplaceOneAsync(filter, transaction, cancellationToken: cancellationToken);
                return result.ModifiedCount > 0 ? transaction : null;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(UpdateTransactionAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(UpdateTransactionAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<bool> DeleteTransactionAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(DeleteTransactionAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Finance.BuildTransactionByIdFilter(id, userId);
                var result = await Collection.DeleteOneAsync(filter, cancellationToken);
                return result.DeletedCount > 0;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(DeleteTransactionAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(DeleteTransactionAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<List<FinanceTransaction>> GetAllTransactionsForExportAsync(LoggingProperties loggingProperties, string userId, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetAllTransactionsForExportAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Finance.BuildTransactionDateRangeFilter(userId, startDate, endDate);
                return await Collection.Find(filter)
                    .SortByDescending(t => t.TransactionDate)
                    .ToListAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetAllTransactionsForExportAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetAllTransactionsForExportAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<decimal> GetCreditCardOutstandingAsync(LoggingProperties loggingProperties, string cardId, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetCreditCardOutstandingAsync), watch.ElapsedMilliseconds);
                var chargesFilter = Filter.Finance.BuildCreditCardChargesFilter(userId, cardId);
                var paymentsFilter = Filter.Finance.BuildCreditCardPaymentsFilter(userId, cardId);

                var chargesTask = Collection.Find(chargesFilter).Project(t => t.Amount).ToListAsync(cancellationToken);
                var paymentsTask = Collection.Find(paymentsFilter).Project(t => t.Amount).ToListAsync(cancellationToken);

                await Task.WhenAll(chargesTask, paymentsTask);

                var totalCharges = chargesTask.Result.Sum();
                var totalPayments = paymentsTask.Result.Sum();

                return Math.Max(0, totalCharges - totalPayments);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetCreditCardOutstandingAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetCreditCardOutstandingAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<Dictionary<string, decimal>> GetAllCreditCardOutstandingsAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetAllCreditCardOutstandingsAsync), watch.ElapsedMilliseconds);

                var filter = Filter.Finance.BuildAllCreditCardOutstandingsFilter(userId);

                var grouped = await Collection.Aggregate()
                    .Match(filter)
                    .Group(
                        t => new { t.CreditCardId, t.TransactionType },
                        g => new { g.Key.CreditCardId, g.Key.TransactionType, Total = g.Sum(x => x.Amount) })
                    .ToListAsync(cancellationToken);

                var map = new Dictionary<string, decimal>();
                foreach (var item in grouped)
                {
                    if (string.IsNullOrWhiteSpace(item.CreditCardId)) continue;
                    map.TryGetValue(item.CreditCardId, out var current);

                    if (item.TransactionType == FinanceTransactionType.Expense || item.TransactionType == FinanceTransactionType.Investment)
                    {
                        map[item.CreditCardId] = current + item.Total;
                    }
                    else if (item.TransactionType == FinanceTransactionType.CreditCardPayment)
                    {
                        map[item.CreditCardId] = current - item.Total;
                    }
                }

                foreach (var key in map.Keys.ToList())
                {
                    if (map[key] < 0m) map[key] = 0m;
                }

                return map;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetAllCreditCardOutstandingsAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetAllCreditCardOutstandingsAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<decimal> GetCategorySpentAsync(LoggingProperties loggingProperties, string userId, string category, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetCategorySpentAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Finance.BuildCategorySpentFilter(userId, category, startDate, endDate);
                var txs = await Collection.Find(filter).Project(t => t.Amount).ToListAsync(cancellationToken);
                return txs.Sum();
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetCategorySpentAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetCategorySpentAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<Dictionary<string, decimal>> GetCategorySpentsBatchAsync(LoggingProperties loggingProperties, string userId, IEnumerable<string> categories, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetCategorySpentsBatchAsync), watch.ElapsedMilliseconds);
                var categoryList = categories.Where(c => !string.IsNullOrWhiteSpace(c)).Distinct().ToList();
                if (categoryList.Count == 0)
                {
                    return new Dictionary<string, decimal>();
                }

                var filter = Filter.Finance.BuildCategorySpentsBatchFilter(userId, categoryList, startDate, endDate);
                var grouped = await Collection.Aggregate()
                    .Match(filter)
                    .Group(t => t.Category, g => new { Category = g.Key, Total = g.Sum(x => x.Amount) })
                    .ToListAsync(cancellationToken);

                return grouped.ToDictionary(g => g.Category, g => g.Total);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetCategorySpentsBatchAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetCategorySpentsBatchAsync), watch.ElapsedMilliseconds);
            }
        }
    }
}
