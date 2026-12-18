using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.Interfaces.Repositories;
using FinPulse.Domain.Common;
using FinPulse.Domain.Entities;

namespace FinPulse.Infrastructure.Repositories
{
    public class InvestmentRepository : BaseRepository<Investment>, IInvestmentRepository
    {
        public override string DbCollectionName => Constants.Collection.Investments;

        public InvestmentRepository(IConfiguration configuration, IMongoClient client)
            : base(configuration, client)
        {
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

        public async Task<Investment> CreateInvestmentAsync(LoggingProperties loggingProperties, Investment investment, CancellationToken cancellationToken = default)
        {
            await Collection.InsertOneAsync(investment, cancellationToken: cancellationToken);
            return investment;
        }

        public async Task<Investment?> GetInvestmentByIdAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Builders<Investment>.Filter.And(
                Builders<Investment>.Filter.Eq(i => i.Id, id),
                Builders<Investment>.Filter.Eq(i => i.UserId, userId));
            return await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<List<Investment>> GetInvestmentsByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Builders<Investment>.Filter.Eq(i => i.UserId, userId);
            return await Collection.Find(filter).SortByDescending(i => i.InvestmentDate).ToListAsync(cancellationToken);
        }

        public async Task<Investment?> UpdateInvestmentAsync(LoggingProperties loggingProperties, Investment investment, CancellationToken cancellationToken = default)
        {
            var filter = Builders<Investment>.Filter.And(
                Builders<Investment>.Filter.Eq(i => i.Id, investment.Id),
                Builders<Investment>.Filter.Eq(i => i.UserId, investment.UserId));
            var result = await Collection.ReplaceOneAsync(filter, investment, cancellationToken: cancellationToken);
            return result.ModifiedCount > 0 ? investment : null;
        }

        public async Task<bool> DeleteInvestmentAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Builders<Investment>.Filter.And(
                Builders<Investment>.Filter.Eq(i => i.Id, id),
                Builders<Investment>.Filter.Eq(i => i.UserId, userId));
            var result = await Collection.DeleteOneAsync(filter, cancellationToken);
            return result.DeletedCount > 0;
        }
    }
}
