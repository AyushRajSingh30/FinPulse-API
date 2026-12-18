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

    public class RecurringTransactionRepository : BaseRepository<RecurringTransaction>, IRecurringTransactionRepository
    {
        public override string DbCollectionName => Constants.Collection.RecurringTransactions;
        private readonly ILogger _logger;

        public RecurringTransactionRepository(ILoggerProvider logger, IConfiguration configuration, IMongoClient client)
            : base(configuration, client)
        {
            _logger = logger.GetLogger<RecurringTransactionRepository>();
            DefineIndexes();
        }

        protected override void DefineIndexes()
        {
            try
            {
                var keys = Builders<RecurringTransaction>.IndexKeys;
                Collection.Indexes.CreateOne(new CreateIndexModel<RecurringTransaction>(
                    keys.Combine(
                        keys.Ascending(r => r.UserId),
                        keys.Ascending(r => r.IsActive)),
                    new CreateIndexOptions { Name = "idx_recurring_user_active" }));
            }
            catch
            {
                // Ignore if index creation fails or index already exists
            }
        }

        public async Task<List<RecurringTransaction>> GetRecurringAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetRecurringAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Finance.BuildRecurringFilter(userId);
                return await Collection.Find(filter).ToListAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetRecurringAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetRecurringAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<RecurringTransaction> CreateRecurringAsync(LoggingProperties loggingProperties, RecurringTransaction recurring, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(CreateRecurringAsync), watch.ElapsedMilliseconds);
                await Collection.InsertOneAsync(recurring, cancellationToken: cancellationToken);
                return recurring;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(CreateRecurringAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(CreateRecurringAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<bool> DeleteRecurringAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(DeleteRecurringAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Finance.BuildRecurringByIdFilter(id, userId);
                var result = await Collection.DeleteOneAsync(filter, cancellationToken);
                return result.DeletedCount > 0;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(DeleteRecurringAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(DeleteRecurringAsync), watch.ElapsedMilliseconds);
            }
        }
    }
}
