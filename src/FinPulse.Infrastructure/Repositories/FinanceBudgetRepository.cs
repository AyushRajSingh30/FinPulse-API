using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.Interfaces.Repositories;
using FinPulse.Application.Interfaces.Services;
using FinPulse.Application.Logging;
using FinPulse.Domain.Common;
using FinPulse.Domain.Entities;

namespace FinPulse.Infrastructure.Repositories
{
    using ILogger = Serilog.ILogger;

    public class FinanceBudgetRepository : BaseRepository<FinanceBudget>, IFinanceBudgetRepository
    {
        public override string DbCollectionName => Constants.Collection.FinanceBudgets;
        private readonly ILogger _logger;

        public FinanceBudgetRepository(ILoggerProvider logger, IConfiguration configuration, IMongoClient client)
            : base(configuration, client)
        {
            _logger = logger.GetLogger<FinanceBudgetRepository>();
            DefineIndexes();
        }

        protected override void DefineIndexes()
        {
            try
            {
                var keys = Builders<FinanceBudget>.IndexKeys;
                Collection.Indexes.CreateOne(new CreateIndexModel<FinanceBudget>(
                    keys.Combine(
                        keys.Ascending(b => b.UserId),
                        keys.Ascending(b => b.Year),
                        keys.Ascending(b => b.Month)),
                    new CreateIndexOptions { Name = "idx_budget_user_year_month" }));
            }
            catch
            {
                // Ignore if index creation fails or index already exists
            }
        }

        public async Task<List<FinanceBudget>> GetBudgetsAsync(LoggingProperties loggingProperties, string userId, int month, int year, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetBudgetsAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Finance.BuildBudgetsFilter(userId, month, year);
                return await Collection.Find(filter).ToListAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetBudgetsAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetBudgetsAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<FinanceBudget> CreateOrUpdateBudgetAsync(LoggingProperties loggingProperties, FinanceBudget budget, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(CreateOrUpdateBudgetAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Finance.BuildBudgetLookupFilter(budget.UserId, budget.Category, budget.Month, budget.Year);

                var existing = await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
                if (existing != null)
                {
                    budget.Id = existing.Id;
                    budget.CreatedOn = existing.CreatedOn;
                    budget.ModifiedOn = DateTime.UtcNow;
                    await Collection.ReplaceOneAsync(filter, budget, cancellationToken: cancellationToken);
                    return budget;
                }

                budget.CreatedOn = DateTime.UtcNow;
                budget.ModifiedOn = DateTime.UtcNow;
                await Collection.InsertOneAsync(budget, cancellationToken: cancellationToken);
                return budget;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(CreateOrUpdateBudgetAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(CreateOrUpdateBudgetAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<bool> DeleteBudgetAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(DeleteBudgetAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Finance.BuildBudgetByIdFilter(id, userId);
                var result = await Collection.DeleteOneAsync(filter, cancellationToken);
                return result.DeletedCount > 0;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(DeleteBudgetAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(DeleteBudgetAsync), watch.ElapsedMilliseconds);
            }
        }
    }
}
