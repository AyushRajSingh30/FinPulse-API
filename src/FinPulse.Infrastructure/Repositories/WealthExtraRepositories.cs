using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.Interfaces.Repositories;
using FinPulse.Domain.Common;
using FinPulse.Domain.Entities;

namespace FinPulse.Infrastructure.Repositories
{
    public class NetWorthSnapshotRepository : BaseRepository<NetWorthSnapshot>, INetWorthSnapshotRepository
    {
        public override string DbCollectionName => Constants.Collection.NetWorthSnapshots;

        public NetWorthSnapshotRepository(IConfiguration configuration, IMongoClient client)
            : base(configuration, client)
        {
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
            var filter = Builders<NetWorthSnapshot>.Filter.Eq(s => s.UserId, userId);
            var list = await Collection.Find(filter)
                .SortByDescending(s => s.Year)
                .ThenByDescending(s => s.Month)
                .Limit(months)
                .ToListAsync(cancellationToken);

            list.Reverse();
            return list;
        }

        public async Task<NetWorthSnapshot> UpsertMonthlySnapshotAsync(LoggingProperties loggingProperties, NetWorthSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            var filter = Builders<NetWorthSnapshot>.Filter.And(
                Builders<NetWorthSnapshot>.Filter.Eq(s => s.UserId, snapshot.UserId),
                Builders<NetWorthSnapshot>.Filter.Eq(s => s.Year, snapshot.Year),
                Builders<NetWorthSnapshot>.Filter.Eq(s => s.Month, snapshot.Month));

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
    }

    public class InvestmentTransactionRepository : BaseRepository<InvestmentTransaction>, IInvestmentTransactionRepository
    {
        public override string DbCollectionName => Constants.Collection.InvestmentTransactions;

        public InvestmentTransactionRepository(IConfiguration configuration, IMongoClient client)
            : base(configuration, client)
        {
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
            }
            catch { }
        }

        public async Task<InvestmentTransaction> CreateAsync(LoggingProperties loggingProperties, InvestmentTransaction tx, CancellationToken cancellationToken = default)
        {
            await Collection.InsertOneAsync(tx, cancellationToken: cancellationToken);
            return tx;
        }

        public async Task<List<InvestmentTransaction>> GetByInvestmentIdAsync(LoggingProperties loggingProperties, string investmentId, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Builders<InvestmentTransaction>.Filter.And(
                Builders<InvestmentTransaction>.Filter.Eq(t => t.UserId, userId),
                Builders<InvestmentTransaction>.Filter.Eq(t => t.InvestmentId, investmentId));
            return await Collection.Find(filter).SortByDescending(t => t.TransactionDate).ToListAsync(cancellationToken);
        }

        public async Task<List<InvestmentTransaction>> GetAllByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Builders<InvestmentTransaction>.Filter.Eq(t => t.UserId, userId);
            return await Collection.Find(filter).SortByDescending(t => t.TransactionDate).ToListAsync(cancellationToken);
        }
    }
}
