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

    public class InvestmentRepository : BaseRepository<Investment>, IInvestmentRepository
    {
        public override string DbCollectionName => Constants.Collection.Investments;
        private readonly ILogger? _logger;

        public InvestmentRepository(IConfiguration configuration, IMongoClient client, ILoggerProvider? logger = null)
            : base(configuration, client)
        {
            _logger = logger?.GetLogger<InvestmentRepository>();
            DefineIndexes();
        }

        protected override void DefineIndexes()
        {
            try
            {
                var keys = Builders<Investment>.IndexKeys;
                Collection.Indexes.CreateOne(new CreateIndexModel<Investment>(
                    keys.Combine(keys.Ascending(i => i.UserId), keys.Ascending(i => i.AssetType)),
                    new CreateIndexOptions { Name = "idx_inv_user_type" }));
            }
            catch { }
        }

        public Task<Investment> CreateInvestmentAsync(LoggingProperties loggingProperties, Investment investment, CancellationToken cancellationToken = default)
            => ExecuteWithLoggingAsync(loggingProperties, nameof(CreateInvestmentAsync), async () =>
            {
                await Collection.InsertOneAsync(investment, cancellationToken: cancellationToken);
                return investment;
            });

        public Task<Investment?> GetInvestmentByIdAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
            => ExecuteWithLoggingAsync(loggingProperties, nameof(GetInvestmentByIdAsync), () =>
            {
                var filter = Filter.Wealth.BuildInvestmentByIdAndUserFilter(id, userId);
                return Collection.Find(filter).FirstOrDefaultAsync(cancellationToken)!;
            });

        public Task<List<Investment>> GetInvestmentsByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
            => ExecuteWithLoggingAsync(loggingProperties, nameof(GetInvestmentsByUserIdAsync), () =>
            {
                var filter = Filter.Wealth.BuildInvestmentsByUserFilter(userId);
                return Collection.Find(filter).SortByDescending(i => i.InvestmentDate).ToListAsync(cancellationToken);
            });

        public Task<Investment?> UpdateInvestmentAsync(LoggingProperties loggingProperties, Investment investment, CancellationToken cancellationToken = default)
            => ExecuteWithLoggingAsync(loggingProperties, nameof(UpdateInvestmentAsync), async () =>
            {
                var filter = Filter.Wealth.BuildInvestmentByIdAndUserFilter(investment.Id, investment.UserId);
                var result = await Collection.ReplaceOneAsync(filter, investment, cancellationToken: cancellationToken);
                return result.ModifiedCount > 0 ? investment : null;
            });

        public Task<bool> DeleteInvestmentAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
            => ExecuteWithLoggingAsync(loggingProperties, nameof(DeleteInvestmentAsync), async () =>
            {
                var filter = Filter.Wealth.BuildInvestmentByIdAndUserFilter(id, userId);
                var result = await Collection.DeleteOneAsync(filter, cancellationToken);
                return result.DeletedCount > 0;
            });

        public Task<List<Investment>> GetActiveInvestmentsForAutomationAsync(CancellationToken cancellationToken = default)
        {
            var lp = new LoggingProperties { CorrelationId = Guid.NewGuid(), EndPoint = "Hangfire:WealthAutomation" };
            return ExecuteWithLoggingAsync(lp, nameof(GetActiveInvestmentsForAutomationAsync), () =>
            {
                var builder = Builders<Investment>.Filter;
                var filter = builder.And(
                    builder.Eq(i => i.Status, Domain.Enums.InvestmentStatus.Active),
                    builder.Or(
                        builder.Eq(i => i.AutoRecordMonthly, true),
                        builder.And(
                            builder.Eq(i => i.AssetType, Domain.Enums.AssetType.MutualFund),
                            builder.Ne(i => i.ExternalSymbol, null),
                            builder.Ne(i => i.ExternalSymbol, string.Empty)
                        )
                    )
                );
                return Collection.Find(filter).ToListAsync(cancellationToken);
            });
        }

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
