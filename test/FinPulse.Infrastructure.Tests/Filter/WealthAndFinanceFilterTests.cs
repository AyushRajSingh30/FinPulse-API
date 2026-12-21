using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
using FinPulse.Domain.Entities;
using FinPulse.Infrastructure.Filter;

namespace FinPulse.Infrastructure.Tests.Filter
{
    public class WealthAndFinanceFilterTests
    {
        private const string ValidObjectId = "507f1f77bcf86cd799439011";
        private const string ValidObjectId2 = "507f1f77bcf86cd799439012";

        [Fact]
        public void FinanceFilter_BuildAllCreditCardOutstandingsFilter_RendersWithoutObjectIdEmptyStringError()
        {
            var filter = Infrastructure.Filter.Finance.BuildAllCreditCardOutstandingsFilter(ValidObjectId);
            var rendered = filter.Render(new RenderArgs<FinanceTransaction>(
                BsonSerializer.SerializerRegistry.GetSerializer<FinanceTransaction>(),
                BsonSerializer.SerializerRegistry));

            Assert.Contains("creditCardId", rendered.ToString());
        }

        [Fact]
        public void FinanceFilter_BuildCategoriesFilter_RendersWithoutObjectIdEmptyStringError()
        {
            var filter = Infrastructure.Filter.Finance.BuildCategoriesFilter(ValidObjectId);
            var rendered = filter.Render(new RenderArgs<FinanceCategory>(
                BsonSerializer.SerializerRegistry.GetSerializer<FinanceCategory>(),
                BsonSerializer.SerializerRegistry));

            Assert.Contains("userId", rendered.ToString());
        }

        [Fact]
        public void FinanceFilter_BuildCategorySpentsBatchFilter_ThrowsOnEmptyUserId()
        {
            Assert.Throws<ArgumentException>(() =>
                Infrastructure.Filter.Finance.BuildCategorySpentsBatchFilter(
                    "", new[] { "Food" }, DateTime.UtcNow.AddDays(-7), DateTime.UtcNow));
        }

        [Fact]
        public void WealthFilter_AllBuilders_ReturnNonNullDefinitionsAndRenderCleanly()
        {
            Assert.NotNull(Wealth.BuildLoanByIdAndUserFilter(ValidObjectId2, ValidObjectId));
            Assert.NotNull(Wealth.BuildLoansByUserFilter(ValidObjectId));
            Assert.NotNull(Wealth.BuildLoanTransactionsByLoanFilter(ValidObjectId2, ValidObjectId));
            Assert.NotNull(Wealth.BuildLoanTransactionsByUserFilter(ValidObjectId));
            Assert.NotNull(Wealth.BuildInvestmentByIdAndUserFilter(ValidObjectId2, ValidObjectId));
            Assert.NotNull(Wealth.BuildInvestmentsByUserFilter(ValidObjectId));
            Assert.NotNull(Wealth.BuildInvestmentTransactionsByInvestmentFilter(ValidObjectId2, ValidObjectId));
            Assert.NotNull(Wealth.BuildInvestmentTransactionsByUserFilter(ValidObjectId));
            Assert.NotNull(Wealth.BuildGoalByIdAndUserFilter(ValidObjectId2, ValidObjectId));
            Assert.NotNull(Wealth.BuildGoalsByUserFilter(ValidObjectId));
            Assert.NotNull(Wealth.BuildGoalCategoryDeleteFilter(ValidObjectId2, ValidObjectId));
            Assert.NotNull(Wealth.BuildSnapshotsByUserFilter(ValidObjectId));
            Assert.NotNull(Wealth.BuildSnapshotUpsertFilter(ValidObjectId, 2026, 12));

            var goalCatFilter = Wealth.BuildGoalCategoriesFilter(ValidObjectId);
            var rendered = goalCatFilter.Render(new RenderArgs<GoalCategoryItem>(
                BsonSerializer.SerializerRegistry.GetSerializer<GoalCategoryItem>(),
                BsonSerializer.SerializerRegistry));

            Assert.Contains("UserId", rendered.ToString());
        }
    }
}
