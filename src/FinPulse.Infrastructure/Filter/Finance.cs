using MongoDB.Bson;
using MongoDB.Driver;
using System.Text.RegularExpressions;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Domain.Entities;
using FinPulse.Domain.Enums;

namespace FinPulse.Infrastructure.Filter
{
    public static class Finance
    {
        #region Transactions

        public static FilterDefinition<FinanceTransaction> BuildTransactionByIdFilter(string id, string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            var builder = Builders<FinanceTransaction>.Filter;
            return builder.And(
                builder.Eq(t => t.Id, id),
                builder.Eq(t => t.UserId, userId)
            );
        }

        public static FilterDefinition<FinanceTransaction> BuildTransactionsPagedFilter(string userId, FinanceTransactionFilterDto filter)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            var builder = Builders<FinanceTransaction>.Filter;
            var filters = new List<FilterDefinition<FinanceTransaction>>
            {
                builder.Eq(t => t.UserId, userId)
            };

            if (filter.StartDate.HasValue)
            {
                filters.Add(builder.Gte(t => t.TransactionDate, filter.StartDate.Value));
            }

            if (filter.EndDate.HasValue)
            {
                filters.Add(builder.Lte(t => t.TransactionDate, filter.EndDate.Value));
            }

            if (filter.TransactionType.HasValue)
            {
                filters.Add(builder.Eq(t => t.TransactionType, filter.TransactionType.Value));
            }

            if (!string.IsNullOrWhiteSpace(filter.Category))
            {
                filters.Add(builder.Eq(t => t.Category, filter.Category));
            }

            if (filter.PaymentMethod.HasValue)
            {
                filters.Add(builder.Eq(t => t.PaymentMethod, filter.PaymentMethod.Value));
            }

            if (!string.IsNullOrWhiteSpace(filter.CreditCardId))
            {
                filters.Add(builder.Eq(t => t.CreditCardId, filter.CreditCardId));
            }

            if (!string.IsNullOrWhiteSpace(filter.SearchQuery))
            {
                var regex = new BsonRegularExpression(Regex.Escape(filter.SearchQuery.Trim()), "i");
                filters.Add(builder.Or(
                    builder.Regex(t => t.Description, regex),
                    builder.Regex(t => t.Category, regex),
                    builder.Regex(t => t.SubCategory, regex)
                ));
            }

            return builder.And(filters);
        }

        public static FilterDefinition<FinanceTransaction> BuildTransactionDateRangeFilter(string userId, DateTime startDate, DateTime endDate)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            var builder = Builders<FinanceTransaction>.Filter;
            return builder.And(
                builder.Eq(t => t.UserId, userId),
                builder.Gte(t => t.TransactionDate, startDate),
                builder.Lte(t => t.TransactionDate, endDate)
            );
        }

        public static FilterDefinition<FinanceTransaction> BuildCategoryBreakdownFilter(string userId, DateTime startDate, DateTime endDate, FinanceTransactionType? type = null)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            var builder = Builders<FinanceTransaction>.Filter;
            var filterList = new List<FilterDefinition<FinanceTransaction>>
            {
                builder.Eq(t => t.UserId, userId),
                builder.Gte(t => t.TransactionDate, startDate),
                builder.Lte(t => t.TransactionDate, endDate)
            };

            if (type.HasValue)
            {
                filterList.Add(builder.Eq(t => t.TransactionType, type.Value));
            }
            else
            {
                filterList.Add(builder.Eq(t => t.TransactionType, FinanceTransactionType.Expense));
            }

            return builder.And(filterList);
        }

        public static FilterDefinition<FinanceTransaction> BuildPaymentMethodBreakdownFilter(string userId, DateTime startDate, DateTime endDate)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            var builder = Builders<FinanceTransaction>.Filter;
            return builder.And(
                builder.Eq(t => t.UserId, userId),
                builder.Eq(t => t.TransactionType, FinanceTransactionType.Expense),
                builder.Gte(t => t.TransactionDate, startDate),
                builder.Lte(t => t.TransactionDate, endDate)
            );
        }

        public static FilterDefinition<FinanceTransaction> BuildCategorySpentFilter(string userId, string category, DateTime startDate, DateTime endDate)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            var builder = Builders<FinanceTransaction>.Filter;
            return builder.And(
                builder.Eq(t => t.UserId, userId),
                builder.Eq(t => t.Category, category),
                builder.Eq(t => t.TransactionType, FinanceTransactionType.Expense),
                builder.Gte(t => t.TransactionDate, startDate),
                builder.Lte(t => t.TransactionDate, endDate)
            );
        }

        public static FilterDefinition<FinanceTransaction> BuildCategorySpentsBatchFilter(string userId, IEnumerable<string> categories, DateTime startDate, DateTime endDate)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            var builder = Builders<FinanceTransaction>.Filter;
            return builder.And(
                builder.Eq(t => t.UserId, userId),
                builder.In(t => t.Category, categories),
                builder.Eq(t => t.TransactionType, FinanceTransactionType.Expense),
                builder.Gte(t => t.TransactionDate, startDate),
                builder.Lte(t => t.TransactionDate, endDate)
            );
        }

        #endregion

        #region Credit Cards

        public static FilterDefinition<CreditCard> BuildCreditCardByIdFilter(string id, string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            var builder = Builders<CreditCard>.Filter;
            return builder.And(
                builder.Eq(c => c.Id, id),
                builder.Eq(c => c.UserId, userId)
            );
        }

        public static FilterDefinition<CreditCard> BuildCreditCardByUserIdFilter(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            return Builders<CreditCard>.Filter.Eq(c => c.UserId, userId);
        }

        public static FilterDefinition<FinanceTransaction> BuildCreditCardChargesFilter(string userId, string cardId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            var builder = Builders<FinanceTransaction>.Filter;
            return builder.And(
                builder.Eq(t => t.UserId, userId),
                builder.Eq(t => t.CreditCardId, cardId),
                builder.In(t => t.TransactionType, new[] { FinanceTransactionType.Expense, FinanceTransactionType.Investment })
            );
        }

        public static FilterDefinition<FinanceTransaction> BuildCreditCardPaymentsFilter(string userId, string cardId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            var builder = Builders<FinanceTransaction>.Filter;
            return builder.And(
                builder.Eq(t => t.UserId, userId),
                builder.Eq(t => t.CreditCardId, cardId),
                builder.Eq(t => t.TransactionType, FinanceTransactionType.CreditCardPayment)
            );
        }

        public static FilterDefinition<FinanceTransaction> BuildAllCreditCardOutstandingsFilter(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            var builder = Builders<FinanceTransaction>.Filter;
            return builder.And(
                builder.Eq(t => t.UserId, userId),
                builder.Exists(t => t.CreditCardId),
                builder.Ne(t => t.CreditCardId, null)
            );
        }

        #endregion

        #region Categories

        public static FilterDefinition<FinanceCategory> BuildCategoriesFilter(string userId)
        {
            var builder = Builders<FinanceCategory>.Filter;
            return builder.Or(
                builder.Eq(c => c.UserId, userId),
                builder.Eq(c => c.UserId, null),
                builder.Exists(c => c.UserId, false)
            );
        }

        public static FilterDefinition<FinanceCategory> BuildCategoryDeleteFilter(string id, string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            var builder = Builders<FinanceCategory>.Filter;
            return builder.And(
                builder.Eq(c => c.Id, id),
                builder.Eq(c => c.UserId, userId),
                builder.Eq(c => c.IsCustom, true)
            );
        }

        #endregion

        #region Budgets

        public static FilterDefinition<FinanceBudget> BuildBudgetsFilter(string userId, int month, int year)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            var builder = Builders<FinanceBudget>.Filter;
            return builder.And(
                builder.Eq(b => b.UserId, userId),
                builder.Or(
                    builder.And(
                        builder.Eq(b => b.Month, month),
                        builder.Eq(b => b.Year, year)
                    ),
                    builder.And(
                        builder.Eq(b => b.Month, 0),
                        builder.Eq(b => b.Year, 0)
                    )
                )
            );
        }

        public static FilterDefinition<FinanceBudget> BuildBudgetLookupFilter(string userId, string category, int month, int year)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            var builder = Builders<FinanceBudget>.Filter;
            return builder.And(
                builder.Eq(b => b.UserId, userId),
                builder.Eq(b => b.Category, category),
                builder.Eq(b => b.Month, month),
                builder.Eq(b => b.Year, year)
            );
        }

        public static FilterDefinition<FinanceBudget> BuildBudgetByIdFilter(string id, string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            var builder = Builders<FinanceBudget>.Filter;
            return builder.And(
                builder.Eq(b => b.Id, id),
                builder.Eq(b => b.UserId, userId)
            );
        }

        #endregion

        #region Recurring

        public static FilterDefinition<RecurringTransaction> BuildRecurringFilter(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            return Builders<RecurringTransaction>.Filter.Eq(r => r.UserId, userId);
        }

        public static FilterDefinition<RecurringTransaction> BuildRecurringByIdFilter(string id, string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            var builder = Builders<RecurringTransaction>.Filter;
            return builder.And(
                builder.Eq(r => r.Id, id),
                builder.Eq(r => r.UserId, userId)
            );
        }

        #endregion
    }
}
