using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.Interfaces.Repositories;
using FinPulse.Application.Interfaces.Services;
using FinPulse.Application.Logging;
using FinPulse.Domain.Common;
using FinPulse.Domain.Entities;
using FinPulse.Domain.Enums;

namespace FinPulse.Infrastructure.Repositories
{
    using ILogger = Serilog.ILogger;

    public class FinanceCategoryRepository : BaseRepository<FinanceCategory>, IFinanceCategoryRepository
    {
        public override string DbCollectionName => Constants.Collection.FinanceCategories;
        private readonly ILogger _logger;

        public FinanceCategoryRepository(ILoggerProvider logger, IConfiguration configuration, IMongoClient client)
            : base(configuration, client)
        {
            _logger = logger.GetLogger<FinanceCategoryRepository>();
            DefineIndexes();
        }

        protected override void DefineIndexes()
        {
            try
            {
                var keys = Builders<FinanceCategory>.IndexKeys;
                Collection.Indexes.CreateOne(new CreateIndexModel<FinanceCategory>(
                    keys.Combine(
                        keys.Ascending(c => c.UserId),
                        keys.Ascending(c => c.Name)),
                    new CreateIndexOptions { Name = "idx_category_user_name" }));
            }
            catch
            {
                // Ignore if index creation fails or index already exists
            }
        }

        public async Task<List<FinanceCategory>> GetCategoriesAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetCategoriesAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Finance.BuildCategoriesFilter(userId);
                var categories = await Collection.Find(filter).SortBy(c => c.Name).ToListAsync(cancellationToken);

                if (!categories.Any())
                {
                    categories = GetDefaultCategories();
                    try
                    {
                        await Collection.InsertManyAsync(categories, cancellationToken: cancellationToken);
                    }
                    catch
                    {
                        // Ignore concurrency if seeded by another request
                    }
                }

                return categories;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetCategoriesAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetCategoriesAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<FinanceCategory> CreateCategoryAsync(LoggingProperties loggingProperties, FinanceCategory category, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(CreateCategoryAsync), watch.ElapsedMilliseconds);
                await Collection.InsertOneAsync(category, cancellationToken: cancellationToken);
                return category;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(CreateCategoryAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(CreateCategoryAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<bool> DeleteCategoryAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(DeleteCategoryAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Finance.BuildCategoryDeleteFilter(id, userId);
                var result = await Collection.DeleteOneAsync(filter, cancellationToken);
                return result.DeletedCount > 0;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(DeleteCategoryAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(DeleteCategoryAsync), watch.ElapsedMilliseconds);
            }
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
    }
}
