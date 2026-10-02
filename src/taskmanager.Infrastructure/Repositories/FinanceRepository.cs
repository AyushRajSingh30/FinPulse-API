using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using MongoDB.Bson;
using MongoDB.Driver;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using taskmanager.Domain.Entities;
using taskmanager.Domain.Enums;

namespace taskmanager.Infrastructure.Repositories
{
    using ILogger = Serilog.ILogger;

    public class FinanceRepository : BaseRepository<FinanceTransaction>, IFinanceRepository
    {
        public override string DbCollectionName => Constants.Collection.FinanceTransactions;
        private readonly IMongoDatabase _database;
        private readonly IMongoCollection<CreditCard> _creditCardsCollection;
        private readonly IMongoCollection<FinanceCategory> _categoriesCollection;
        private readonly IMongoCollection<FinanceBudget> _budgetsCollection;
        private readonly IMongoCollection<RecurringTransaction> _recurringCollection;
        private readonly ILogger _logger;

        public FinanceRepository(ILoggerProvider logger, IConfiguration configuration, IMongoClient client) : base(configuration, client)
        {
            _logger = logger.GetLogger<FinanceRepository>();
            _database = client.GetDatabase(configuration[Constants.MongoDb.DatabaseName]);
            _creditCardsCollection = _database.GetCollection<CreditCard>(Constants.Collection.CreditCards);
            _categoriesCollection = _database.GetCollection<FinanceCategory>(Constants.Collection.FinanceCategories);
            _budgetsCollection = _database.GetCollection<FinanceBudget>(Constants.Collection.FinanceBudgets);
            _recurringCollection = _database.GetCollection<RecurringTransaction>(Constants.Collection.RecurringTransactions);

            DefineIndexes();
        }

        protected override void DefineIndexes()
        {
            try
            {
                var txIndexKeys = Builders<FinanceTransaction>.IndexKeys;

                // 1. Compound Index: User + TransactionDate (desc)
                Collection.Indexes.CreateOne(new CreateIndexModel<FinanceTransaction>(
                    txIndexKeys.Combine(
                        txIndexKeys.Ascending(t => t.UserId),
                        txIndexKeys.Descending(t => t.TransactionDate)
                    ),
                    new CreateIndexOptions { Name = "idx_tx_user_date" }
                ));

                // 2. Compound Index: User + Category
                Collection.Indexes.CreateOne(new CreateIndexModel<FinanceTransaction>(
                    txIndexKeys.Combine(
                        txIndexKeys.Ascending(t => t.UserId),
                        txIndexKeys.Ascending(t => t.Category)
                    ),
                    new CreateIndexOptions { Name = "idx_tx_user_category" }
                ));

                // 3. Compound Index: User + TransactionType + TransactionDate
                Collection.Indexes.CreateOne(new CreateIndexModel<FinanceTransaction>(
                    txIndexKeys.Combine(
                        txIndexKeys.Ascending(t => t.UserId),
                        txIndexKeys.Ascending(t => t.TransactionType),
                        txIndexKeys.Descending(t => t.TransactionDate)
                    ),
                    new CreateIndexOptions { Name = "idx_tx_user_type_date" }
                ));

                // 4. Compound Index: User + PaymentMethod
                Collection.Indexes.CreateOne(new CreateIndexModel<FinanceTransaction>(
                    txIndexKeys.Combine(
                        txIndexKeys.Ascending(t => t.UserId),
                        txIndexKeys.Ascending(t => t.PaymentMethod)
                    ),
                    new CreateIndexOptions { Name = "idx_tx_user_payment_method" }
                ));

                // 5. Compound Index: User + CreditCardId
                Collection.Indexes.CreateOne(new CreateIndexModel<FinanceTransaction>(
                    txIndexKeys.Combine(
                        txIndexKeys.Ascending(t => t.UserId),
                        txIndexKeys.Ascending(t => t.CreditCardId)
                    ),
                    new CreateIndexOptions { Name = "idx_tx_user_card_id" }
                ));

                // 6. Credit Card Indexes
                var cardIndexKeys = Builders<CreditCard>.IndexKeys;
                _creditCardsCollection.Indexes.CreateOne(new CreateIndexModel<CreditCard>(
                    cardIndexKeys.Combine(
                        cardIndexKeys.Ascending(c => c.UserId),
                        cardIndexKeys.Ascending(c => c.IsActive)
                    ),
                    new CreateIndexOptions { Name = "idx_card_user_active" }
                ));
            }
            catch
            {
                // Ignore if index creation fails or index already exists
            }
        }

        #region Transactions

        public async Task<FinanceTransaction> CreateTransactionAsync(LoggingProperties loggingProperties, FinanceTransaction transaction, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(CreateTransactionAsync), watch.ElapsedMilliseconds);
                await Collection.InsertOneAsync(transaction, cancellationToken: cancellationToken);
                return transaction;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(CreateTransactionAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(CreateTransactionAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<FinanceTransaction?> GetTransactionByIdAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Builders<FinanceTransaction>.Filter.And(
                Builders<FinanceTransaction>.Filter.Eq(t => t.Id, id),
                Builders<FinanceTransaction>.Filter.Eq(t => t.UserId, userId)
            );
            return await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<(List<FinanceTransaction> Items, long TotalCount)> GetTransactionsPagedAsync(
            LoggingProperties loggingProperties,
            string userId,
            FinanceTransactionFilterDto filter,
            CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetTransactionsPagedAsync), watch.ElapsedMilliseconds);

                var filterBuilder = Builders<FinanceTransaction>.Filter;
                var filters = new List<FilterDefinition<FinanceTransaction>>
                {
                    filterBuilder.Eq(t => t.UserId, userId)
                };

                if (filter.StartDate.HasValue)
                {
                    filters.Add(filterBuilder.Gte(t => t.TransactionDate, filter.StartDate.Value));
                }

                if (filter.EndDate.HasValue)
                {
                    filters.Add(filterBuilder.Lte(t => t.TransactionDate, filter.EndDate.Value));
                }

                if (filter.TransactionType.HasValue)
                {
                    filters.Add(filterBuilder.Eq(t => t.TransactionType, filter.TransactionType.Value));
                }

                if (!string.IsNullOrWhiteSpace(filter.Category))
                {
                    filters.Add(filterBuilder.Eq(t => t.Category, filter.Category));
                }

                if (filter.PaymentMethod.HasValue)
                {
                    filters.Add(filterBuilder.Eq(t => t.PaymentMethod, filter.PaymentMethod.Value));
                }

                if (!string.IsNullOrWhiteSpace(filter.CreditCardId))
                {
                    filters.Add(filterBuilder.Eq(t => t.CreditCardId, filter.CreditCardId));
                }

                if (!string.IsNullOrWhiteSpace(filter.SearchQuery))
                {
                    var regex = new BsonRegularExpression(Regex.Escape(filter.SearchQuery.Trim()), "i");
                    filters.Add(filterBuilder.Or(
                        filterBuilder.Regex(t => t.Description, regex),
                        filterBuilder.Regex(t => t.Category, regex),
                        filterBuilder.Regex(t => t.SubCategory, regex)
                    ));
                }

                var combinedFilter = filterBuilder.And(filters);
                var totalCount = await Collection.CountDocumentsAsync(combinedFilter, cancellationToken: cancellationToken);

                var sort = filter.SortBy switch
                {
                    "date_asc" => Builders<FinanceTransaction>.Sort.Ascending(t => t.TransactionDate),
                    "amount_desc" => Builders<FinanceTransaction>.Sort.Descending(t => t.Amount),
                    "amount_asc" => Builders<FinanceTransaction>.Sort.Ascending(t => t.Amount),
                    _ => Builders<FinanceTransaction>.Sort.Descending(t => t.TransactionDate)
                };

                var page = Math.Max(1, filter.PageNumber);
                var size = Math.Max(1, Math.Min(100, filter.PageSize));
                var skip = (page - 1) * size;

                var items = await Collection.Find(combinedFilter)
                    .Sort(sort)
                    .Skip(skip)
                    .Limit(size)
                    .ToListAsync(cancellationToken);

                return (items, totalCount);
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetTransactionsPagedAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<FinanceTransaction?> UpdateTransactionAsync(LoggingProperties loggingProperties, FinanceTransaction transaction, CancellationToken cancellationToken = default)
        {
            var filter = Builders<FinanceTransaction>.Filter.And(
                Builders<FinanceTransaction>.Filter.Eq(t => t.Id, transaction.Id),
                Builders<FinanceTransaction>.Filter.Eq(t => t.UserId, transaction.UserId)
            );

            var result = await Collection.ReplaceOneAsync(filter, transaction, cancellationToken: cancellationToken);
            return result.ModifiedCount > 0 ? transaction : null;
        }

        public async Task<bool> DeleteTransactionAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Builders<FinanceTransaction>.Filter.And(
                Builders<FinanceTransaction>.Filter.Eq(t => t.Id, id),
                Builders<FinanceTransaction>.Filter.Eq(t => t.UserId, userId)
            );

            var result = await Collection.DeleteOneAsync(filter, cancellationToken);
            return result.DeletedCount > 0;
        }

        public async Task<List<FinanceTransaction>> GetAllTransactionsForExportAsync(LoggingProperties loggingProperties, string userId, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default)
        {
            var filterBuilder = Builders<FinanceTransaction>.Filter;
            var filter = filterBuilder.And(
                filterBuilder.Eq(t => t.UserId, userId),
                filterBuilder.Gte(t => t.TransactionDate, startDate),
                filterBuilder.Lte(t => t.TransactionDate, endDate)
            );

            return await Collection.Find(filter)
                .SortByDescending(t => t.TransactionDate)
                .ToListAsync(cancellationToken);
        }

        #endregion

        #region Credit Cards

        public async Task<CreditCard> CreateCreditCardAsync(LoggingProperties loggingProperties, CreditCard card, CancellationToken cancellationToken = default)
        {
            await _creditCardsCollection.InsertOneAsync(card, cancellationToken: cancellationToken);
            return card;
        }

        public async Task<CreditCard?> GetCreditCardByIdAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Builders<CreditCard>.Filter.And(
                Builders<CreditCard>.Filter.Eq(c => c.Id, id),
                Builders<CreditCard>.Filter.Eq(c => c.UserId, userId)
            );
            return await _creditCardsCollection.Find(filter).FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<List<CreditCard>> GetCreditCardsByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Builders<CreditCard>.Filter.Eq(c => c.UserId, userId);
            return await _creditCardsCollection.Find(filter).SortBy(c => c.CardName).ToListAsync(cancellationToken);
        }

        public async Task<CreditCard?> UpdateCreditCardAsync(LoggingProperties loggingProperties, CreditCard card, CancellationToken cancellationToken = default)
        {
            var filter = Builders<CreditCard>.Filter.And(
                Builders<CreditCard>.Filter.Eq(c => c.Id, card.Id),
                Builders<CreditCard>.Filter.Eq(c => c.UserId, card.UserId)
            );
            var result = await _creditCardsCollection.ReplaceOneAsync(filter, card, cancellationToken: cancellationToken);
            return result.ModifiedCount > 0 ? card : null;
        }

        public async Task<bool> DeleteCreditCardAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Builders<CreditCard>.Filter.And(
                Builders<CreditCard>.Filter.Eq(c => c.Id, id),
                Builders<CreditCard>.Filter.Eq(c => c.UserId, userId)
            );
            var result = await _creditCardsCollection.DeleteOneAsync(filter, cancellationToken);
            return result.DeletedCount > 0;
        }

        public async Task<decimal> GetCreditCardOutstandingAsync(LoggingProperties loggingProperties, string cardId, string userId, CancellationToken cancellationToken = default)
        {
            // Outstanding = Total expenses/investments charged to credit card - Total credit card payments made to this card
            var chargesFilter = Builders<FinanceTransaction>.Filter.And(
                Builders<FinanceTransaction>.Filter.Eq(t => t.UserId, userId),
                Builders<FinanceTransaction>.Filter.Eq(t => t.CreditCardId, cardId),
                Builders<FinanceTransaction>.Filter.In(t => t.TransactionType, new[] { FinanceTransactionType.Expense, FinanceTransactionType.Investment })
            );

            var paymentsFilter = Builders<FinanceTransaction>.Filter.And(
                Builders<FinanceTransaction>.Filter.Eq(t => t.UserId, userId),
                Builders<FinanceTransaction>.Filter.Eq(t => t.CreditCardId, cardId),
                Builders<FinanceTransaction>.Filter.Eq(t => t.TransactionType, FinanceTransactionType.CreditCardPayment)
            );

            var chargesList = await Collection.Find(chargesFilter).Project(t => t.Amount).ToListAsync(cancellationToken);
            var paymentsList = await Collection.Find(paymentsFilter).Project(t => t.Amount).ToListAsync(cancellationToken);

            var totalCharges = chargesList.Sum();
            var totalPayments = paymentsList.Sum();

            return Math.Max(0, totalCharges - totalPayments);
        }

        #endregion

        #region Categories

        public async Task<List<FinanceCategory>> GetCategoriesAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Builders<FinanceCategory>.Filter.Or(
                Builders<FinanceCategory>.Filter.Eq(c => c.UserId, userId),
                Builders<FinanceCategory>.Filter.Eq(c => c.UserId, null),
                Builders<FinanceCategory>.Filter.Eq(c => c.UserId, string.Empty)
            );

            var categories = await _categoriesCollection.Find(filter).SortBy(c => c.Name).ToListAsync(cancellationToken);
            if (!categories.Any())
            {
                // Seed default categories
                categories = GetDefaultCategories();
                try
                {
                    await _categoriesCollection.InsertManyAsync(categories, cancellationToken: cancellationToken);
                }
                catch
                {
                    // Ignore concurrency if seeded by another request
                }
            }

            return categories;
        }

        public async Task<FinanceCategory> CreateCategoryAsync(LoggingProperties loggingProperties, FinanceCategory category, CancellationToken cancellationToken = default)
        {
            await _categoriesCollection.InsertOneAsync(category, cancellationToken: cancellationToken);
            return category;
        }

        public async Task<bool> DeleteCategoryAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Builders<FinanceCategory>.Filter.And(
                Builders<FinanceCategory>.Filter.Eq(c => c.Id, id),
                Builders<FinanceCategory>.Filter.Eq(c => c.UserId, userId),
                Builders<FinanceCategory>.Filter.Eq(c => c.IsCustom, true)
            );
            var result = await _categoriesCollection.DeleteOneAsync(filter, cancellationToken);
            return result.DeletedCount > 0;
        }

        private static List<FinanceCategory> GetDefaultCategories()
        {
            return new List<FinanceCategory>
            {
                // Needs
                new() { Name = "Rent", Group = "Needs", Type = FinanceTransactionType.Expense, SubCategories = new() { "House Rent", "Maintenance", "Parking" } },
                new() { Name = "Electricity", Group = "Needs", Type = FinanceTransactionType.Expense, SubCategories = new() { "Power Bill" } },
                new() { Name = "Internet", Group = "Needs", Type = FinanceTransactionType.Expense, SubCategories = new() { "Broadband", "Wi-Fi" } },
                new() { Name = "Mobile", Group = "Needs", Type = FinanceTransactionType.Expense, SubCategories = new() { "Recharge", "Postpaid" } },
                new() { Name = "Groceries", Group = "Needs", Type = FinanceTransactionType.Expense, SubCategories = new() { "Supermarket", "Vegetables", "Dairy" } },
                new() { Name = "Food", Group = "Needs", Type = FinanceTransactionType.Expense, SubCategories = new() { "Breakfast", "Lunch", "Dinner", "Snacks" } },
                new() { Name = "Petrol", Group = "Needs", Type = FinanceTransactionType.Expense, SubCategories = new() { "Bike Petrol", "Car Fuel", "CNG" } },
                new() { Name = "Transportation", Group = "Needs", Type = FinanceTransactionType.Expense, SubCategories = new() { "Cab/Auto", "Metro", "Bus", "Train" } },
                new() { Name = "Medical", Group = "Needs", Type = FinanceTransactionType.Expense, SubCategories = new() { "Pharmacy", "Doctor Consultation", "Lab Tests" } },
                new() { Name = "Insurance", Group = "Needs", Type = FinanceTransactionType.Expense, SubCategories = new() { "Health Insurance", "Term Life", "Vehicle Insurance" } },
                new() { Name = "Education", Group = "Needs", Type = FinanceTransactionType.Expense, SubCategories = new() { "Tuition", "Courses", "Books" } },
                new() { Name = "EMI", Group = "Needs", Type = FinanceTransactionType.Expense, SubCategories = new() { "Home Loan EMI", "Car Loan EMI", "Bike Loan EMI", "Personal Loan EMI", "Education Loan EMI", "Credit Card EMI", "Gadget EMI" } },

                // Lifestyle
                new() { Name = "Restaurant", Group = "Lifestyle", Type = FinanceTransactionType.Expense, SubCategories = new() { "Dining Out", "Cafes", "Fine Dining" } },
                new() { Name = "Outside Food", Group = "Lifestyle", Type = FinanceTransactionType.Expense, SubCategories = new() { "Zomato", "Swiggy", "Street Food" } },
                new() { Name = "Shopping", Group = "Lifestyle", Type = FinanceTransactionType.Expense, SubCategories = new() { "Clothing", "Electronics", "Footwear", "Home" } },
                new() { Name = "Entertainment", Group = "Lifestyle", Type = FinanceTransactionType.Expense, SubCategories = new() { "Events", "Outing", "Concerts" } },
                new() { Name = "Travel", Group = "Lifestyle", Type = FinanceTransactionType.Expense, SubCategories = new() { "Flights", "Hotels", "Holiday" } },
                new() { Name = "Movies", Group = "Lifestyle", Type = FinanceTransactionType.Expense, SubCategories = new() { "Cinema", "Popcorn" } },
                new() { Name = "Gaming", Group = "Lifestyle", Type = FinanceTransactionType.Expense, SubCategories = new() { "Games", "In-game purchases" } },
                new() { Name = "Subscriptions", Group = "Lifestyle", Type = FinanceTransactionType.Expense, SubCategories = new() { "Netflix", "Spotify", "Amazon Prime", "YouTube" } },

                // Financial / Investments
                new() { Name = "Mutual Funds", Group = "Financial", Type = FinanceTransactionType.Investment, SubCategories = new() { "SIP", "Lumpsum", "Index Funds" } },
                new() { Name = "Stocks", Group = "Financial", Type = FinanceTransactionType.Investment, SubCategories = new() { "Equity", "ETFs", "IPOs" } },
                new() { Name = "Gold", Group = "Financial", Type = FinanceTransactionType.Investment, SubCategories = new() { "Physical Gold", "SGB", "Digital Gold" } },
                new() { Name = "Jewellery", Group = "Financial", Type = FinanceTransactionType.Investment, SubCategories = new() { "Gold Jewellery", "Silver" } },
                new() { Name = "FD", Group = "Financial", Type = FinanceTransactionType.Investment, SubCategories = new() { "Bank Fixed Deposit" } },
                new() { Name = "RD", Group = "Financial", Type = FinanceTransactionType.Investment, SubCategories = new() { "Recurring Deposit" } },
                new() { Name = "Emergency Fund", Group = "Financial", Type = FinanceTransactionType.Investment, SubCategories = new() { "Savings Stash" } },

                // Income
                new() { Name = "Salary", Group = "Income", Type = FinanceTransactionType.Income, SubCategories = new() { "Primary Job", "Bonus" } },
                new() { Name = "Freelance", Group = "Income", Type = FinanceTransactionType.Income, SubCategories = new() { "Client Work", "Consulting" } },
                new() { Name = "Dividends", Group = "Income", Type = FinanceTransactionType.Income, SubCategories = new() { "Stock Dividends", "MF Returns" } },
                new() { Name = "Interest", Group = "Income", Type = FinanceTransactionType.Income, SubCategories = new() { "Savings Interest", "FD Interest" } },
                new() { Name = "Rental Income", Group = "Income", Type = FinanceTransactionType.Income, SubCategories = new() { "Tenant Rent" } },

                // Other
                new() { Name = "Gifts", Group = "Other", Type = FinanceTransactionType.Expense, SubCategories = new() { "Family", "Friends" } },
                new() { Name = "Personal", Group = "Other", Type = FinanceTransactionType.Expense, SubCategories = new() { "Haircut/Salon", "Care" } },
                new() { Name = "Miscellaneous", Group = "Other", Type = FinanceTransactionType.Expense, SubCategories = new() { "General" } }
            };
        }

        #endregion

        #region Budgets

        public async Task<List<FinanceBudget>> GetBudgetsAsync(LoggingProperties loggingProperties, string userId, int month, int year, CancellationToken cancellationToken = default)
        {
            var filter = Builders<FinanceBudget>.Filter.And(
                Builders<FinanceBudget>.Filter.Eq(b => b.UserId, userId),
                Builders<FinanceBudget>.Filter.Or(
                    Builders<FinanceBudget>.Filter.And(
                        Builders<FinanceBudget>.Filter.Eq(b => b.Month, month),
                        Builders<FinanceBudget>.Filter.Eq(b => b.Year, year)
                    ),
                    Builders<FinanceBudget>.Filter.And(
                        Builders<FinanceBudget>.Filter.Eq(b => b.Month, 0),
                        Builders<FinanceBudget>.Filter.Eq(b => b.Year, 0)
                    )
                )
            );

            return await _budgetsCollection.Find(filter).ToListAsync(cancellationToken);
        }

        public async Task<FinanceBudget> CreateOrUpdateBudgetAsync(LoggingProperties loggingProperties, FinanceBudget budget, CancellationToken cancellationToken = default)
        {
            var filter = Builders<FinanceBudget>.Filter.And(
                Builders<FinanceBudget>.Filter.Eq(b => b.UserId, budget.UserId),
                Builders<FinanceBudget>.Filter.Eq(b => b.Category, budget.Category),
                Builders<FinanceBudget>.Filter.Eq(b => b.Month, budget.Month),
                Builders<FinanceBudget>.Filter.Eq(b => b.Year, budget.Year)
            );

            var existing = await _budgetsCollection.Find(filter).FirstOrDefaultAsync(cancellationToken);
            if (existing != null)
            {
                budget.Id = existing.Id;
                budget.CreatedOn = existing.CreatedOn;
                budget.ModifiedOn = DateTime.UtcNow;
                await _budgetsCollection.ReplaceOneAsync(filter, budget, cancellationToken: cancellationToken);
                return budget;
            }

            budget.CreatedOn = DateTime.UtcNow;
            budget.ModifiedOn = DateTime.UtcNow;
            await _budgetsCollection.InsertOneAsync(budget, cancellationToken: cancellationToken);
            return budget;
        }

        public async Task<bool> DeleteBudgetAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Builders<FinanceBudget>.Filter.And(
                Builders<FinanceBudget>.Filter.Eq(b => b.Id, id),
                Builders<FinanceBudget>.Filter.Eq(b => b.UserId, userId)
            );
            var result = await _budgetsCollection.DeleteOneAsync(filter, cancellationToken);
            return result.DeletedCount > 0;
        }

        #endregion

        #region Recurring

        public async Task<List<RecurringTransaction>> GetRecurringAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Builders<RecurringTransaction>.Filter.Eq(r => r.UserId, userId);
            return await _recurringCollection.Find(filter).ToListAsync(cancellationToken);
        }

        public async Task<RecurringTransaction> CreateRecurringAsync(LoggingProperties loggingProperties, RecurringTransaction recurring, CancellationToken cancellationToken = default)
        {
            await _recurringCollection.InsertOneAsync(recurring, cancellationToken: cancellationToken);
            return recurring;
        }

        public async Task<bool> DeleteRecurringAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Builders<RecurringTransaction>.Filter.And(
                Builders<RecurringTransaction>.Filter.Eq(r => r.Id, id),
                Builders<RecurringTransaction>.Filter.Eq(r => r.UserId, userId)
            );
            var result = await _recurringCollection.DeleteOneAsync(filter, cancellationToken);
            return result.DeletedCount > 0;
        }

        #endregion

        #region Aggregation Queries

        public async Task<(decimal Income, decimal Expenses, decimal Investments, decimal Transfers)> GetPeriodTotalsAsync(
            LoggingProperties loggingProperties,
            string userId,
            DateTime startDate,
            DateTime endDate,
            CancellationToken cancellationToken = default)
        {
            var filterBuilder = Builders<FinanceTransaction>.Filter;
            var filter = filterBuilder.And(
                filterBuilder.Eq(t => t.UserId, userId),
                filterBuilder.Gte(t => t.TransactionDate, startDate),
                filterBuilder.Lte(t => t.TransactionDate, endDate)
            );

            var transactions = await Collection.Find(filter).ToListAsync(cancellationToken);

            decimal income = 0;
            decimal expenses = 0;
            decimal investments = 0;
            decimal transfers = 0;

            foreach (var t in transactions)
            {
                switch (t.TransactionType)
                {
                    case FinanceTransactionType.Income:
                        income += t.Amount;
                        break;
                    case FinanceTransactionType.Expense:
                        expenses += t.Amount;
                        break;
                    case FinanceTransactionType.Investment:
                        investments += t.Amount;
                        break;
                    case FinanceTransactionType.Transfer:
                        transfers += t.Amount;
                        break;
                    case FinanceTransactionType.CreditCardPayment:
                        // CreditCardPayment is explicitly excluded from Expenses/Income/Investments!
                        break;
                }
            }

            return (income, expenses, investments, transfers);
        }

        public async Task<List<CategorySummaryItem>> GetCategoryBreakdownAsync(
            LoggingProperties loggingProperties,
            string userId,
            DateTime startDate,
            DateTime endDate,
            FinanceTransactionType? type = null,
            CancellationToken cancellationToken = default)
        {
            var filterBuilder = Builders<FinanceTransaction>.Filter;
            var filterList = new List<FilterDefinition<FinanceTransaction>>
            {
                filterBuilder.Eq(t => t.UserId, userId),
                filterBuilder.Gte(t => t.TransactionDate, startDate),
                filterBuilder.Lte(t => t.TransactionDate, endDate)
            };

            if (type.HasValue)
            {
                filterList.Add(filterBuilder.Eq(t => t.TransactionType, type.Value));
            }
            else
            {
                // Default to Expense
                filterList.Add(filterBuilder.Eq(t => t.TransactionType, FinanceTransactionType.Expense));
            }

            var transactions = await Collection.Find(filterBuilder.And(filterList)).ToListAsync(cancellationToken);

            var totalAmount = transactions.Sum(t => t.Amount);

            var grouped = transactions
                .GroupBy(t => t.Category)
                .Select(g =>
                {
                    var catTotal = g.Sum(x => x.Amount);
                    var subCats = g
                        .GroupBy(x => string.IsNullOrWhiteSpace(x.SubCategory) ? "General" : x.SubCategory)
                        .Select(sg => new SubCategorySummaryItem
                        {
                            SubCategory = sg.Key,
                            Amount = sg.Sum(y => y.Amount),
                            TransactionCount = sg.Count()
                        })
                        .OrderByDescending(sg => sg.Amount)
                        .ToList();

                    return new CategorySummaryItem
                    {
                        Category = g.Key,
                        Amount = catTotal,
                        Percentage = totalAmount > 0 ? Math.Round((catTotal / totalAmount) * 100, 2) : 0,
                        TransactionCount = g.Count(),
                        SubCategories = subCats
                    };
                })
                .OrderByDescending(c => c.Amount)
                .ToList();

            return grouped;
        }

        public async Task<List<PaymentMethodSummaryItem>> GetPaymentMethodBreakdownAsync(
            LoggingProperties loggingProperties,
            string userId,
            DateTime startDate,
            DateTime endDate,
            CancellationToken cancellationToken = default)
        {
            var filterBuilder = Builders<FinanceTransaction>.Filter;
            var filter = filterBuilder.And(
                filterBuilder.Eq(t => t.UserId, userId),
                filterBuilder.Eq(t => t.TransactionType, FinanceTransactionType.Expense),
                filterBuilder.Gte(t => t.TransactionDate, startDate),
                filterBuilder.Lte(t => t.TransactionDate, endDate)
            );

            var transactions = await Collection.Find(filter).ToListAsync(cancellationToken);
            var totalExpense = transactions.Sum(t => t.Amount);

            var grouped = transactions
                .GroupBy(t => t.PaymentMethod)
                .Select(g =>
                {
                    var methodTotal = g.Sum(x => x.Amount);
                    return new PaymentMethodSummaryItem
                    {
                        PaymentMethod = g.Key,
                        MethodName = g.Key switch
                        {
                            PaymentMethod.Cash => "Cash",
                            PaymentMethod.UPI => "UPI",
                            PaymentMethod.CreditCard => "Credit Card",
                            PaymentMethod.DebitCard => "Debit Card",
                            PaymentMethod.BankTransfer => "Bank Transfer",
                            _ => "Other"
                        },
                        Amount = methodTotal,
                        Percentage = totalExpense > 0 ? Math.Round((methodTotal / totalExpense) * 100, 2) : 0,
                        TransactionCount = g.Count()
                    };
                })
                .OrderByDescending(m => m.Amount)
                .ToList();

            return grouped;
        }

        public async Task<List<MonthTrendItem>> GetMonthlyTrendAsync(LoggingProperties loggingProperties, string userId, int year, CancellationToken cancellationToken = default)
        {
            var startDate = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(year, 12, 31, 23, 59, 59, DateTimeKind.Utc);

            var filterBuilder = Builders<FinanceTransaction>.Filter;
            var filter = filterBuilder.And(
                filterBuilder.Eq(t => t.UserId, userId),
                filterBuilder.Gte(t => t.TransactionDate, startDate),
                filterBuilder.Lte(t => t.TransactionDate, endDate)
            );

            var transactions = await Collection.Find(filter).ToListAsync(cancellationToken);

            var months = new List<MonthTrendItem>();
            string[] monthNames = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };

            for (int m = 1; m <= 12; m++)
            {
                var monthTxs = transactions.Where(t => t.TransactionDate.Month == m).ToList();
                var income = monthTxs.Where(t => t.TransactionType == FinanceTransactionType.Income).Sum(t => t.Amount);
                var expenses = monthTxs.Where(t => t.TransactionType == FinanceTransactionType.Expense).Sum(t => t.Amount);
                var investments = monthTxs.Where(t => t.TransactionType == FinanceTransactionType.Investment).Sum(t => t.Amount);

                months.Add(new MonthTrendItem
                {
                    Month = m,
                    Year = year,
                    MonthName = monthNames[m - 1],
                    Income = income,
                    Expenses = expenses,
                    Investments = investments,
                    NetRemaining = income - expenses - investments
                });
            }

            return months;
        }

        public async Task<List<DailyTrendItem>> GetDailyTrendAsync(LoggingProperties loggingProperties, string userId, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default)
        {
            var filterBuilder = Builders<FinanceTransaction>.Filter;
            var filter = filterBuilder.And(
                filterBuilder.Eq(t => t.UserId, userId),
                filterBuilder.Gte(t => t.TransactionDate, startDate),
                filterBuilder.Lte(t => t.TransactionDate, endDate)
            );

            var transactions = await Collection.Find(filter).ToListAsync(cancellationToken);

            var days = (endDate.Date - startDate.Date).Days + 1;
            var result = new List<DailyTrendItem>();

            for (int i = 0; i < Math.Min(days, 31); i++)
            {
                var currentDay = startDate.Date.AddDays(i);
                var dayTxs = transactions.Where(t => t.TransactionDate.Date == currentDay).ToList();

                result.Add(new DailyTrendItem
                {
                    Date = currentDay.ToString("dd MMM"),
                    Expenses = dayTxs.Where(t => t.TransactionType == FinanceTransactionType.Expense).Sum(t => t.Amount),
                    Income = dayTxs.Where(t => t.TransactionType == FinanceTransactionType.Income).Sum(t => t.Amount)
                });
            }

            return result;
        }

        public async Task<decimal> GetCategorySpentAsync(LoggingProperties loggingProperties, string userId, string category, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default)
        {
            var filterBuilder = Builders<FinanceTransaction>.Filter;
            var filter = filterBuilder.And(
                filterBuilder.Eq(t => t.UserId, userId),
                filterBuilder.Eq(t => t.Category, category),
                filterBuilder.Eq(t => t.TransactionType, FinanceTransactionType.Expense),
                filterBuilder.Gte(t => t.TransactionDate, startDate),
                filterBuilder.Lte(t => t.TransactionDate, endDate)
            );

            var txs = await Collection.Find(filter).Project(t => t.Amount).ToListAsync(cancellationToken);
            return txs.Sum();
        }

        #endregion
    }
}
