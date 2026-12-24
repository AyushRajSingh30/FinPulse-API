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

    public class FinancialGoalRepository : BaseRepository<FinancialGoal>, IFinancialGoalRepository
    {
        public override string DbCollectionName => Constants.Collection.FinancialGoals;
        private readonly ILogger? _logger;

        public FinancialGoalRepository(IConfiguration configuration, IMongoClient client, ILoggerProvider? logger = null)
            : base(configuration, client)
        {
            _logger = logger?.GetLogger<FinancialGoalRepository>();
            DefineIndexes();
        }

        protected override void DefineIndexes()
        {
            try
            {
                var keys = Builders<FinancialGoal>.IndexKeys;
                Collection.Indexes.CreateOne(new CreateIndexModel<FinancialGoal>(
                    keys.Ascending(g => g.UserId),
                    new CreateIndexOptions { Name = "idx_goal_user" }));
            }
            catch { }
        }

        public Task<FinancialGoal> CreateGoalAsync(LoggingProperties loggingProperties, FinancialGoal goal, CancellationToken cancellationToken = default)
            => ExecuteWithLoggingAsync(loggingProperties, nameof(CreateGoalAsync), async () =>
            {
                await Collection.InsertOneAsync(goal, cancellationToken: cancellationToken);
                return goal;
            });

        public Task<FinancialGoal?> GetGoalByIdAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
            => ExecuteWithLoggingAsync<FinancialGoal?>(loggingProperties, nameof(GetGoalByIdAsync), async () =>
            {
                var filter = Filter.Wealth.BuildGoalByIdAndUserFilter(id, userId);
                return await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
            });

        public Task<List<FinancialGoal>> GetGoalsByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
            => ExecuteWithLoggingAsync(loggingProperties, nameof(GetGoalsByUserIdAsync), () =>
            {
                var filter = Filter.Wealth.BuildGoalsByUserFilter(userId);
                return Collection.Find(filter).SortBy(g => g.TargetDate).ToListAsync(cancellationToken);
            });

        public Task<FinancialGoal?> UpdateGoalAsync(LoggingProperties loggingProperties, FinancialGoal goal, CancellationToken cancellationToken = default)
            => ExecuteWithLoggingAsync<FinancialGoal?>(loggingProperties, nameof(UpdateGoalAsync), async () =>
            {
                var filter = Filter.Wealth.BuildGoalByIdAndUserFilter(goal.Id, goal.UserId);
                var result = await Collection.ReplaceOneAsync(filter, goal, cancellationToken: cancellationToken);
                return result.ModifiedCount > 0 ? goal : null;
            });

        public Task<bool> DeleteGoalAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
            => ExecuteWithLoggingAsync(loggingProperties, nameof(DeleteGoalAsync), async () =>
            {
                var filter = Filter.Wealth.BuildGoalByIdAndUserFilter(id, userId);
                var result = await Collection.DeleteOneAsync(filter, cancellationToken);
                return result.DeletedCount > 0;
            });

        private async Task<T> ExecuteWithLoggingAsync<T>(LoggingProperties loggingProperties, string methodName, Func<Task<T>> operation)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger?.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, methodName, watch.ElapsedMilliseconds);
                return await operation();
            }
            catch (Exception ex)
            {
                _logger?.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, methodName, ex.Message);
                throw;
            }
            finally
            {
                _logger?.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, methodName, watch.ElapsedMilliseconds);
            }
        }
    }
}
