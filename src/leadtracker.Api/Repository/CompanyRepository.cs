using leadtracker.Api.Common;
using leadtracker.Api.Model.Common;
using leadtracker.Api.Model.Entity;
using leadtracker.Api.Model.ResponseDto;
using leadtracker.Api.Repository.Interfaces;
using LeadTracker.Logging;
using LeadTracker.Model.RequestDto;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace leadtracker.Api.Repository
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = LeadTracker.Logging.ILoggerProvider;

    public class CompanyRepository : BaseRepository<Company>, ICompanyRepository
    {
        public override string DbCollectionName => Constants.Collection.Company;
        private readonly ILogger _logger;

        public CompanyRepository(ILoggerProvider logger, IConfiguration configuration, IMongoClient client) : base(configuration, client)
        {
            _logger = logger.GetLogger<CompanyRepository>();
        }

        /// <summary>
        /// Asynchronously finds a company by their ID.
        /// </summary>
        public async Task<Company?> GetByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetByIdAsync), watch.ElapsedMilliseconds);

                var filter = Builders<Company>.Filter.Eq(c => c.Id, id);
                return await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(GetByIdAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(GetByIdAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Asynchronously finds a company by their name.
        /// </summary>
        public async Task<Company?> GetByNameAsync(LoggingProperties loggingProperties, string name, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetByNameAsync), watch.ElapsedMilliseconds);

                var filter = Builders<Company>.Filter.Eq(c => c.CompanyName, name);
                return await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(GetByNameAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(GetByNameAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Asynchronously finds a company by their email.
        /// </summary>
        public async Task<Company?> GetByEmailAsync(LoggingProperties loggingProperties, string email, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetByEmailAsync), watch.ElapsedMilliseconds);

                var normalizedEmail = email?.Trim().ToLowerInvariant() ?? string.Empty;
                var filter = Builders<Company>.Filter.Eq(c => c.CompanyEmail, normalizedEmail);
                return await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(GetByEmailAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(GetByEmailAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Asynchronously retrieves all companies matching the filter criteria.
        /// </summary>
        public async Task<(List<CompanyListDto> Items, long TotalCount)> GetCompaniesAsync(LoggingProperties loggingProperties, CompanyFilterDto filter, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetCompaniesAsync), watch.ElapsedMilliseconds);

                var builder = Builders<Company>.Filter;
                var mongoFilter = builder.Empty;

                if (!string.IsNullOrEmpty(filter.SearchQuery))
                {
                    var searchRegex = new MongoDB.Bson.BsonRegularExpression($"^{Regex.Escape(filter.SearchQuery)}", "i");
                    var searchFilter = builder.Or(
                        builder.Regex(c => c.CompanyName, searchRegex),
                        builder.Regex(c => c.CompanyEmail, searchRegex)
                    );
                    mongoFilter = builder.And(mongoFilter, searchFilter);
                }

                if (filter.Status.HasValue)
                {
                    mongoFilter = builder.And(mongoFilter, builder.Eq(c => c.Status, filter.Status.Value));
                }

                var totalCount = await Collection.CountDocumentsAsync(mongoFilter, cancellationToken: cancellationToken);

                var items = await Collection.Aggregate()
                    .Match(mongoFilter)
                    .Skip((filter.PageNumber - 1) * filter.PageSize)
                    .Limit(filter.PageSize)
                    .Project<CompanyListDto>(new BsonDocument
                    {
                        { "_id", 0 },
                        { "Id", new BsonDocument("$toString", "$_id") },
                        { "CompanyName", "$companyName" },
                        { "Email", "$companyEmail" },
                        {
                            "PhoneNumber", new BsonDocument("$trim", new BsonDocument("input",
                                new BsonDocument("$concat", new BsonArray
                                {
                                    new BsonDocument("$ifNull", new BsonArray { "$phoneCode", "" }),
                                    " ",
                                    new BsonDocument("$ifNull", new BsonArray { "$phoneNumber", "" })
                                })
                            ))
                        },
                        { "Country", new BsonDocument("$ifNull", new BsonArray { "$address.country", "" }) },
                        { "Status", "$status" }
                    })
                    .ToListAsync(cancellationToken);

                return (items, totalCount);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(GetCompaniesAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(GetCompaniesAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Asynchronously creates a new company.
        /// </summary>
        public async Task CreateAsync(LoggingProperties loggingProperties, Company company, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(CreateAsync), watch.ElapsedMilliseconds);

                await Collection.InsertOneAsync(company, cancellationToken: cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(CreateAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(CreateAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Asynchronously updates an existing company.
        /// </summary>
        public async Task UpdateAsync(LoggingProperties loggingProperties, Company company, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(UpdateAsync), watch.ElapsedMilliseconds);

                var filter = Builders<Company>.Filter.Eq(c => c.Id, company.Id);
                await Collection.ReplaceOneAsync(filter, company, cancellationToken: cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(UpdateAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(UpdateAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Asynchronously deletes a company by their ID.
        /// </summary>
        public async Task<bool> DeleteAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(DeleteAsync), watch.ElapsedMilliseconds);

                var filter = Builders<Company>.Filter.Eq(c => c.Id, id);
                var result = await Collection.DeleteOneAsync(filter, cancellationToken: cancellationToken);
                return result.DeletedCount > 0;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(DeleteAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(DeleteAsync), watch.ElapsedMilliseconds);
            }
        }
    }
}
