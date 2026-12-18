using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.Interfaces.Repositories;
using FinPulse.Domain.Common;
using FinPulse.Domain.Entities;

namespace FinPulse.Infrastructure.Repositories
{
    public class FinancialGoalRepository : BaseRepository<FinancialGoal>, IFinancialGoalRepository
    {
        public override string DbCollectionName => Constants.Collection.FinancialGoals;

        public FinancialGoalRepository(IConfiguration configuration, IMongoClient client)
            : base(configuration, client)
        {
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

        public async Task<FinancialGoal> CreateGoalAsync(LoggingProperties loggingProperties, FinancialGoal goal, CancellationToken cancellationToken = default)
        {
            await Collection.InsertOneAsync(goal, cancellationToken: cancellationToken);
            return goal;
        }

        public async Task<FinancialGoal?> GetGoalByIdAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Builders<FinancialGoal>.Filter.And(
                Builders<FinancialGoal>.Filter.Eq(g => g.Id, id),
                Builders<FinancialGoal>.Filter.Eq(g => g.UserId, userId));
            return await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<List<FinancialGoal>> GetGoalsByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Builders<FinancialGoal>.Filter.Eq(g => g.UserId, userId);
            return await Collection.Find(filter).SortBy(g => g.TargetDate).ToListAsync(cancellationToken);
        }

        public async Task<FinancialGoal?> UpdateGoalAsync(LoggingProperties loggingProperties, FinancialGoal goal, CancellationToken cancellationToken = default)
        {
            var filter = Builders<FinancialGoal>.Filter.And(
                Builders<FinancialGoal>.Filter.Eq(g => g.Id, goal.Id),
                Builders<FinancialGoal>.Filter.Eq(g => g.UserId, goal.UserId));
            var result = await Collection.ReplaceOneAsync(filter, goal, cancellationToken: cancellationToken);
            return result.ModifiedCount > 0 ? goal : null;
        }

        public async Task<bool> DeleteGoalAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Builders<FinancialGoal>.Filter.And(
                Builders<FinancialGoal>.Filter.Eq(g => g.Id, id),
                Builders<FinancialGoal>.Filter.Eq(g => g.UserId, userId));
            var result = await Collection.DeleteOneAsync(filter, cancellationToken);
            return result.DeletedCount > 0;
        }
    }
}
