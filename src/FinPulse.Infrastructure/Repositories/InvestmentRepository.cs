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
            var filter = Filter.Wealth.BuildInvestmentByIdAndUserFilter(id, userId);
            return await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<List<Investment>> GetInvestmentsByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Filter.Wealth.BuildInvestmentsByUserFilter(userId);
            return await Collection.Find(filter).SortByDescending(i => i.InvestmentDate).ToListAsync(cancellationToken);
        }

        public async Task<Investment?> UpdateInvestmentAsync(LoggingProperties loggingProperties, Investment investment, CancellationToken cancellationToken = default)
        {
            var filter = Filter.Wealth.BuildInvestmentByIdAndUserFilter(investment.Id, investment.UserId);
            var result = await Collection.ReplaceOneAsync(filter, investment, cancellationToken: cancellationToken);
            return result.ModifiedCount > 0 ? investment : null;
        }

        public async Task<bool> DeleteInvestmentAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Filter.Wealth.BuildInvestmentByIdAndUserFilter(id, userId);
            var result = await Collection.DeleteOneAsync(filter, cancellationToken);
            return result.DeletedCount > 0;
        }

        public async Task<List<Investment>> GetActiveInvestmentsForAutomationAsync(CancellationToken cancellationToken = default)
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
            return await Collection.Find(filter).ToListAsync(cancellationToken);
        }
    }
}
