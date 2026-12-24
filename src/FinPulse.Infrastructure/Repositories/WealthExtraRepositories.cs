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

    public class NetWorthSnapshotRepository : BaseRepository<NetWorthSnapshot>, INetWorthSnapshotRepository
    {
        public override string DbCollectionName => Constants.Collection.NetWorthSnapshots;
        private readonly ILogger? _logger;

        public NetWorthSnapshotRepository(IConfiguration configuration, IMongoClient client, ILoggerProvider? logger = null)
            : base(configuration, client)
        {
            _logger = logger?.GetLogger<NetWorthSnapshotRepository>();
            DefineIndexes();
        }

        protected override void DefineIndexes()
        {
            try
            {
                var keys = Builders<NetWorthSnapshot>.IndexKeys;
                Collection.Indexes.CreateOne(new CreateIndexModel<NetWorthSnapshot>(
                    keys.Combine(keys.Ascending(s => s.UserId), keys.Descending(s => s.Year), keys.Descending(s => s.Month)),
                    new CreateIndexOptions { Name = "idx_networth_user_ym" }));
            }
            catch { }
        }

        public async Task<List<NetWorthSnapshot>> GetSnapshotsByUserIdAsync(LoggingProperties loggingProperties, string userId, int months = 12, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger?.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetSnapshotsByUserIdAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Wealth.BuildSnapshotsByUserFilter(userId);
                var list = await Collection.Find(filter)
                    .SortByDescending(s => s.Year)
                    .ThenByDescending(s => s.Month)
                    .Limit(months)
                    .ToListAsync(cancellationToken);

                list.Reverse();
                return list;
            }
            catch (Exception ex)
            {
                _logger?.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetSnapshotsByUserIdAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger?.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetSnapshotsByUserIdAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<NetWorthSnapshot> UpsertMonthlySnapshotAsync(LoggingProperties loggingProperties, NetWorthSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger?.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(UpsertMonthlySnapshotAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Wealth.BuildSnapshotUpsertFilter(snapshot.UserId, snapshot.Year, snapshot.Month);

                var existing = await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
                if (existing != null)
                {
                    snapshot.Id = existing.Id;
                    snapshot.CreatedOn = existing.CreatedOn;
                    snapshot.CreatedBy = existing.CreatedBy;
                    await Collection.ReplaceOneAsync(filter, snapshot, cancellationToken: cancellationToken);
                    return snapshot;
                }

                await Collection.InsertOneAsync(snapshot, cancellationToken: cancellationToken);
                return snapshot;
            }
            catch (Exception ex)
            {
                _logger?.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(UpsertMonthlySnapshotAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger?.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(UpsertMonthlySnapshotAsync), watch.ElapsedMilliseconds);
            }
        }
    }

    public class InvestmentTransactionRepository : BaseRepository<InvestmentTransaction>, IInvestmentTransactionRepository
    {
        public override string DbCollectionName => Constants.Collection.InvestmentTransactions;
        private readonly ILogger? _logger;

        public InvestmentTransactionRepository(IConfiguration configuration, IMongoClient client, ILoggerProvider? logger = null)
            : base(configuration, client)
        {
            _logger = logger?.GetLogger<InvestmentTransactionRepository>();
            DefineIndexes();
        }

        protected override void DefineIndexes()
        {
            try
            {
                var keys = Builders<InvestmentTransaction>.IndexKeys;
                Collection.Indexes.CreateOne(new CreateIndexModel<InvestmentTransaction>(
                    keys.Combine(keys.Ascending(t => t.UserId), keys.Ascending(t => t.InvestmentId), keys.Descending(t => t.TransactionDate)),
                    new CreateIndexOptions { Name = "idx_invtx_user_inv_date" }));
                Collection.Indexes.CreateOne(new CreateIndexModel<InvestmentTransaction>(
                    keys.Combine(keys.Ascending(t => t.InvestmentId), keys.Ascending(t => t.IdempotencyKey)),
                    new CreateIndexOptions { Name = "idx_invtx_idempotency", Unique = true, Sparse = true }));
            }
            catch { }
        }

        public async Task<InvestmentTransaction> CreateAsync(LoggingProperties loggingProperties, InvestmentTransaction tx, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger?.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(CreateAsync), watch.ElapsedMilliseconds);
                await Collection.InsertOneAsync(tx, cancellationToken: cancellationToken);
                return tx;
            }
            catch (Exception ex)
            {
                _logger?.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(CreateAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger?.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(CreateAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<List<InvestmentTransaction>> GetByInvestmentIdAsync(LoggingProperties loggingProperties, string investmentId, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger?.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetByInvestmentIdAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Wealth.BuildInvestmentTransactionsByInvestmentFilter(investmentId, userId);
                return await Collection.Find(filter).SortByDescending(t => t.TransactionDate).ToListAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger?.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetByInvestmentIdAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger?.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetByInvestmentIdAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<List<InvestmentTransaction>> GetAllByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger?.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetAllByUserIdAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Wealth.BuildInvestmentTransactionsByUserFilter(userId);
                return await Collection.Find(filter).SortByDescending(t => t.TransactionDate).ToListAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger?.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetAllByUserIdAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger?.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetAllByUserIdAsync), watch.ElapsedMilliseconds);
            }
        }
    }
}
