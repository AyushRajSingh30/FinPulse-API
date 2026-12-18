using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.Interfaces.Repositories;
using FinPulse.Domain.Common;
using FinPulse.Domain.Entities;

namespace FinPulse.Infrastructure.Repositories
{
    public class GoalCategoryRepository : BaseRepository<GoalCategoryItem>, IGoalCategoryRepository
    {
        public override string DbCollectionName => Constants.Collection.GoalCategories;

        public GoalCategoryRepository(IConfiguration configuration, IMongoClient client)
            : base(configuration, client)
        {
            DefineIndexes();
        }

        protected override void DefineIndexes()
        {
            try
            {
                var keys = Builders<GoalCategoryItem>.IndexKeys;
                Collection.Indexes.CreateOne(new CreateIndexModel<GoalCategoryItem>(
                    keys.Combine(keys.Ascending(c => c.UserId), keys.Ascending(c => c.Name)),
                    new CreateIndexOptions { Name = "idx_goal_cat_user_name" }));
            }
            catch { }
        }

        public async Task<List<GoalCategoryItem>> GetGoalCategoriesAsync(
            LoggingProperties loggingProperties,
            string userId,
            CancellationToken cancellationToken = default)
        {
            var filter = Builders<GoalCategoryItem>.Filter.Or(
                Builders<GoalCategoryItem>.Filter.Eq(c => c.UserId, null),
                Builders<GoalCategoryItem>.Filter.Eq(c => c.UserId, string.Empty),
                Builders<GoalCategoryItem>.Filter.Eq(c => c.UserId, userId));

            var categories = await Collection.Find(filter).SortBy(c => c.Name).ToListAsync(cancellationToken);
            if (!categories.Any())
            {
                categories = GetDefaultGoalCategories();
                try
                {
                    await Collection.InsertManyAsync(categories, cancellationToken: cancellationToken);
                }
                catch
                {
                    // Ignore concurrent seed race
                }
            }

            return categories;
        }

        public async Task<GoalCategoryItem> CreateGoalCategoryAsync(
            LoggingProperties loggingProperties,
            GoalCategoryItem category,
            CancellationToken cancellationToken = default)
        {
            await Collection.InsertOneAsync(category, cancellationToken: cancellationToken);
            return category;
        }

        public async Task<bool> DeleteGoalCategoryAsync(
            LoggingProperties loggingProperties,
            string id,
            string userId,
            CancellationToken cancellationToken = default)
        {
            var filter = Builders<GoalCategoryItem>.Filter.And(
                Builders<GoalCategoryItem>.Filter.Eq(c => c.Id, id),
                Builders<GoalCategoryItem>.Filter.Eq(c => c.UserId, userId),
                Builders<GoalCategoryItem>.Filter.Eq(c => c.IsCustom, true));

            var result = await Collection.DeleteOneAsync(filter, cancellationToken);
            return result.DeletedCount > 0;
        }

        private static List<GoalCategoryItem> GetDefaultGoalCategories() => new()
        {
            new() { Name = "Emergency Fund", Description = "Liquid safety buffer (3–12 months expenses)", IsCustom = false },
            new() { Name = "Home & Real Estate", Description = "Home purchase, down payment, or renovation", IsCustom = false },
            new() { Name = "Retirement", Description = "Long-term retirement corpus", IsCustom = false },
            new() { Name = "Education", Description = "Higher studies or skill development", IsCustom = false },
            new() { Name = "Wealth Accumulation", Description = "General long-term wealth building", IsCustom = false },
            new() { Name = "Vehicle", Description = "Car or two-wheeler purchase", IsCustom = false },
            new() { Name = "Travel & Lifestyle", Description = "Planned travel or major lifestyle milestones", IsCustom = false },
            new() { Name = "Tax & Insurance", Description = "Annual tax-saving or insurance corpus", IsCustom = false },
            new() { Name = "Other", Description = "Other personal financial goals", IsCustom = false }
        };
    }
}
