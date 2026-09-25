using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using taskmanager.Domain.Entities;
using taskmanager.Domain.Enums;
using Microsoft.Extensions.Configuration;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace taskmanager.Infrastructure.Repositories
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

    public class UserRepository : BaseRepository<Users>, IUserRepository
    {
        public override string DbCollectionName => Constants.Collection.Users;
        private readonly ILogger _logger;

        public UserRepository(ILoggerProvider logger, IConfiguration configuration, IMongoClient client) : base(configuration, client)
        {
            _logger = logger.GetLogger<UserRepository>();
        }

        /// <summary>
        /// Asynchronously creates a new user.
        /// </summary>
        public async Task CreateAsync(LoggingProperties loggingProperties, Users user, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(CreateAsync), watch.ElapsedMilliseconds);

                if (!string.IsNullOrEmpty(user.Email))
                {
                    user.Email = user.Email.Trim().ToLowerInvariant();
                }

                await Collection.InsertOneAsync(user, cancellationToken: cancellationToken);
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
        /// Asynchronously finds a user by their ID.
        /// </summary>
        public async Task<Users?> GetByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetByIdAsync), watch.ElapsedMilliseconds);

                var filter = Builders<Users>.Filter.Eq(u => u.Id, id);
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
        /// Asynchronously retrieves detailed user information by ID with company and owner lookups.
        /// </summary>
        public async Task<UserDetailDto?> GetUserDetailedByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetUserDetailedByIdAsync), watch.ElapsedMilliseconds);

                var filter = Builders<Users>.Filter.Eq(u => u.Id, id);
                var pipeline = Collection.Aggregate()
                    .Match(filter)
                    .Lookup<Company, BsonDocument>(
                        Constants.Collection.Company,
                        "CompanyId",
                        "_id",
                        "companyDocs"
                    )
                    .Project<UserDetailDto>(new BsonDocument
                    {
                        { "_id", new BsonDocument("$toString", "$_id") },
                        { "fName", new BsonDocument("$ifNull", new BsonArray { "$fName", "$FName" }) },
                        { "lName", new BsonDocument("$ifNull", new BsonArray { "$lName", "$LName" }) },
                        { "email", 1 },
                        { "role", 1 },
                        { "status", 1 },
                        { "phoneCode", new BsonDocument("$ifNull", new BsonArray { "$phoneCode", "$PhoneCode" }) },
                        { "phoneNumber", new BsonDocument("$ifNull", new BsonArray { "$phoneNumber", new BsonDocument("$ifNull", new BsonArray { "$PhoneNumber", new BsonDocument("$ifNull", new BsonArray { "$phone", "$Phone" }) }) }) },
                        { "designation", new BsonDocument("$ifNull", new BsonArray { "$designation", "$Designation" }) },
                        { "profilePicture", new BsonDocument("$ifNull", new BsonArray { "$profilePicture", "$ProfilePicture" }) },
                        { "twoFactorEnabled", new BsonDocument("$ifNull", new BsonArray { "$twoFactorEnabled", "$TwoFactorEnabled" }) },
                        { "authProvider", 1 },
                        {
                            "companyName", new BsonDocument("$ifNull", new BsonArray
                            {
                                new BsonDocument("$arrayElemAt", new BsonArray { "$companyDocs.companyName", 0 }),
                                new BsonDocument("$arrayElemAt", new BsonArray { "$companyDocs.CompanyName", 0 })
                            })
                        }
                    });

                return await pipeline.FirstOrDefaultAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(GetUserDetailedByIdAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(GetUserDetailedByIdAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Asynchronously finds a user by their email address.
        /// </summary>
        public async Task<Users?> GetByEmailAsync(LoggingProperties loggingProperties, string email, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetByEmailAsync), watch.ElapsedMilliseconds);

                var normalizedEmail = email?.Trim().ToLowerInvariant() ?? string.Empty;
                var filter = Builders<Users>.Filter.Eq(u => u.Email, normalizedEmail);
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
        /// Asynchronously finds the primary admin user for a company.
        /// </summary>
        public async Task<Users?> GetPrimaryUserByCompanyIdAsync(LoggingProperties loggingProperties, string companyId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetPrimaryUserByCompanyIdAsync), watch.ElapsedMilliseconds);

                var filter = Builders<Users>.Filter.And(
                    Builders<Users>.Filter.Eq(u => u.CompanyId, companyId),
                    Builders<Users>.Filter.Or(
                        Builders<Users>.Filter.Eq(u => u.IsPrimary, true),
                        Builders<Users>.Filter.Eq(u => u.Role, UserRole.Admin)
                    )
                );
                return await Collection.Find(filter)
                    .Sort(Builders<Users>.Sort.Descending(u => u.IsPrimary).Descending(u => u.CreatedOn))
                    .FirstOrDefaultAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(GetPrimaryUserByCompanyIdAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(GetPrimaryUserByCompanyIdAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Asynchronously retrieves user and company details using a MongoDB aggregation pipeline based on filter criteria.
        /// </summary>
        public async Task<UserCompanyDetailsDto?> GetUserCompanyDetailsAsync(
            LoggingProperties loggingProperties,
            UserCompanyFilterDto filter,
            CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetUserCompanyDetailsAsync), watch.ElapsedMilliseconds);

                var matchFilter = Filter.User.BuildUserCompanyFilter(loggingProperties.CompanyId,filter);

                var result = await Collection.Aggregate()
                    .Match(matchFilter)
                    .Sort(Builders<Users>.Sort.Descending(u => u.IsPrimary).Ascending(u => u.Role))
                    .Limit(1)
                    .Lookup<Company, BsonDocument>(
                        Constants.Collection.Company,
                        "CompanyId",
                        "_id",
                        "companyDetail"
                    )
                    .Unwind("companyDetail", new AggregateUnwindOptions<BsonDocument> { PreserveNullAndEmptyArrays = true })
                    .Project<UserCompanyDetailsDto>(new BsonDocument
                    {
                        { "_id", 1 },
                        { "company", "$companyDetail" },
                        { "primaryContact", new BsonDocument
                            {
                                { "fName", new BsonDocument("$ifNull", new BsonArray { "$fName", "$FName" }) },
                                { "lName", new BsonDocument("$ifNull", new BsonArray { "$lName", "$LName" }) },
                                { "email", "$email" },
                                { "phoneCode", new BsonDocument("$ifNull", new BsonArray { "$phoneCode", "$PhoneCode" }) },
                                { "phoneNumber", new BsonDocument("$ifNull", new BsonArray { "$phoneNumber", "$PhoneNumber" }) },
                                { "designation", new BsonDocument("$ifNull", new BsonArray { "$designation", "$Designation" }) },
                                { "userRole", new BsonDocument("$toString", "$role") },
                                { "role", "$role" },
                                { "isPrimary", new BsonDocument("$ifNull", new BsonArray { "$isPrimary", false }) }
                            }
                        }
                    })
                    .FirstOrDefaultAsync(cancellationToken);

                return result;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(GetUserCompanyDetailsAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(GetUserCompanyDetailsAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Asynchronously retrieves all users associated with a company.
        /// </summary>
        public async Task<List<Users>> GetUsersByCompanyIdAsync(LoggingProperties loggingProperties, string companyId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetUsersByCompanyIdAsync), watch.ElapsedMilliseconds);

                var filter = Builders<Users>.Filter.Eq(u => u.CompanyId, companyId);
                return await Collection.Find(filter).ToListAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(GetUsersByCompanyIdAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(GetUsersByCompanyIdAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Asynchronously retrieves all users matching the filter criteria along with total count.
        /// </summary>
        public async Task<(List<UserListDto> Items, long TotalCount)> GetUsersAsync(LoggingProperties loggingProperties, UserFilterDto filter, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetUsersAsync), watch.ElapsedMilliseconds);

                filter ??= new UserFilterDto();
                filter.CompanyId = !string.IsNullOrWhiteSpace(filter.CompanyId) ? filter.CompanyId : loggingProperties.CompanyId;

                var mongoFilter = Filter.User.BuildFilter(filter);

                var totalCount = await Collection.CountDocumentsAsync(mongoFilter, cancellationToken: cancellationToken);

                var items = await Collection.Aggregate()
                    .Match(mongoFilter)
                    .Skip((filter.PageNumber - 1) * filter.PageSize)
                    .Limit(filter.PageSize)
                    .Project<UserListDto>(new BsonDocument
                    {
                        { "_id", new BsonDocument("$toString", "$_id") },
                        {
                            "name", new BsonDocument("$trim", new BsonDocument("input",
                                new BsonDocument("$concat", new BsonArray
                                {
                                    new BsonDocument("$ifNull", new BsonArray { "$fName", new BsonDocument("$ifNull", new BsonArray { "$FName", "" }) }),
                                    " ",
                                    new BsonDocument("$ifNull", new BsonArray { "$lName", new BsonDocument("$ifNull", new BsonArray { "$LName", "" }) })
                                })
                            ))
                        },
                        { "email", new BsonDocument("$ifNull", new BsonArray { "$email", new BsonDocument("$ifNull", new BsonArray { "$Email", "" }) }) },
                        {
                            "phoneNumber", new BsonDocument("$trim", new BsonDocument("input",
                                new BsonDocument("$concat", new BsonArray
                                {
                                    new BsonDocument("$ifNull", new BsonArray { "$phoneCode", new BsonDocument("$ifNull", new BsonArray { "$PhoneCode", "" }) }),
                                    " ",
                                    new BsonDocument("$ifNull", new BsonArray { "$phoneNumber", new BsonDocument("$ifNull", new BsonArray { "$PhoneNumber", new BsonDocument("$ifNull", new BsonArray { "$phone", new BsonDocument("$ifNull", new BsonArray { "$Phone", "" }) }) }) })
                                })
                            ))
                        },
                        { "role", new BsonDocument("$ifNull", new BsonArray { "$role", "$Role" }) },
                        { "status", new BsonDocument("$ifNull", new BsonArray { "$status", "$Status" }) }
                    })
                    .ToListAsync(cancellationToken);

                return (items, totalCount);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(GetUsersAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(GetUsersAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Asynchronously updates an existing user.
        /// </summary>
        public async Task UpdateAsync(LoggingProperties loggingProperties, Users user, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(UpdateAsync), watch.ElapsedMilliseconds);

                if (!string.IsNullOrEmpty(user.Email))
                {
                    user.Email = user.Email.Trim().ToLowerInvariant();
                }

                var filter = Builders<Users>.Filter.Eq(u => u.Id, user.Id);
                await Collection.ReplaceOneAsync(filter, user, cancellationToken: cancellationToken);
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
        /// Asynchronously deletes a user by their ID.
        /// </summary>
        public async Task<bool> DeleteAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(DeleteAsync), watch.ElapsedMilliseconds);

                var filter = Builders<Users>.Filter.Eq(u => u.Id, id);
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
