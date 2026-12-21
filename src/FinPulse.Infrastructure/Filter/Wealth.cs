using MongoDB.Driver;
using FinPulse.Domain.Entities;

namespace FinPulse.Infrastructure.Filter
{
    public static class Wealth
    {
        #region Loans

        public static FilterDefinition<Loan> BuildLoanByIdAndUserFilter(string id, string userId)
        {
            var builder = Builders<Loan>.Filter;
            return builder.And(
                builder.Eq(l => l.Id, id),
                builder.Eq(l => l.UserId, userId));
        }

        public static FilterDefinition<Loan> BuildLoansByUserFilter(string userId)
            => Builders<Loan>.Filter.Eq(l => l.UserId, userId);

        public static FilterDefinition<LoanTransaction> BuildLoanTransactionsByLoanFilter(string loanId, string userId)
        {
            var builder = Builders<LoanTransaction>.Filter;
            return builder.And(
                builder.Eq(t => t.LoanId, loanId),
                builder.Eq(t => t.UserId, userId));
        }

        public static FilterDefinition<LoanTransaction> BuildLoanTransactionsByUserFilter(string userId)
            => Builders<LoanTransaction>.Filter.Eq(t => t.UserId, userId);

        #endregion

        #region Investments & Transactions

        public static FilterDefinition<Investment> BuildInvestmentByIdAndUserFilter(string id, string userId)
        {
            var builder = Builders<Investment>.Filter;
            return builder.And(
                builder.Eq(i => i.Id, id),
                builder.Eq(i => i.UserId, userId));
        }

        public static FilterDefinition<Investment> BuildInvestmentsByUserFilter(string userId)
            => Builders<Investment>.Filter.Eq(i => i.UserId, userId);

        public static FilterDefinition<InvestmentTransaction> BuildInvestmentTransactionsByInvestmentFilter(string investmentId, string userId)
        {
            var builder = Builders<InvestmentTransaction>.Filter;
            return builder.And(
                builder.Eq(t => t.UserId, userId),
                builder.Eq(t => t.InvestmentId, investmentId));
        }

        public static FilterDefinition<InvestmentTransaction> BuildInvestmentTransactionsByUserFilter(string userId)
            => Builders<InvestmentTransaction>.Filter.Eq(t => t.UserId, userId);

        #endregion

        #region Financial Goals & Categories

        public static FilterDefinition<FinancialGoal> BuildGoalByIdAndUserFilter(string id, string userId)
        {
            var builder = Builders<FinancialGoal>.Filter;
            return builder.And(
                builder.Eq(g => g.Id, id),
                builder.Eq(g => g.UserId, userId));
        }

        public static FilterDefinition<FinancialGoal> BuildGoalsByUserFilter(string userId)
            => Builders<FinancialGoal>.Filter.Eq(g => g.UserId, userId);

        public static FilterDefinition<GoalCategoryItem> BuildGoalCategoriesFilter(string userId)
        {
            var builder = Builders<GoalCategoryItem>.Filter;
            return builder.Or(
                builder.Eq(c => c.UserId, null),
                builder.Exists(c => c.UserId, false),
                builder.Eq(c => c.UserId, userId));
        }

        public static FilterDefinition<GoalCategoryItem> BuildGoalCategoryDeleteFilter(string id, string userId)
        {
            var builder = Builders<GoalCategoryItem>.Filter;
            return builder.And(
                builder.Eq(c => c.Id, id),
                builder.Eq(c => c.UserId, userId),
                builder.Eq(c => c.IsCustom, true));
        }

        #endregion

        #region Net Worth Snapshots

        public static FilterDefinition<NetWorthSnapshot> BuildSnapshotsByUserFilter(string userId)
            => Builders<NetWorthSnapshot>.Filter.Eq(s => s.UserId, userId);

        public static FilterDefinition<NetWorthSnapshot> BuildSnapshotUpsertFilter(string userId, int year, int month)
        {
            var builder = Builders<NetWorthSnapshot>.Filter;
            return builder.And(
                builder.Eq(s => s.UserId, userId),
                builder.Eq(s => s.Year, year),
                builder.Eq(s => s.Month, month));
        }

        #endregion
    }
}
