using leadtracker.Api.Common;
using leadtracker.Api.Model.Common;
using leadtracker.Api.Model.Entity;
using leadtracker.Api.Model.Enum;
using leadtracker.Api.Repository.Interfaces;
using LeadTracker.Logging;
using MongoDB.Driver;
using System.Diagnostics;

namespace leadtracker.Api.Repository
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = LeadTracker.Logging.ILoggerProvider;

    public class UserRepository : BaseRepository<Users>, IUserRepository
    {
        public override string DbCollectionName => Constants.Collection.Users;
        private readonly ILogger _logger;

        public UserRepository(ILoggerProvider logger, IConfiguration configuration, IMongoClient client) : base(configuration, client)
        {
            _logger = logger.GetLogger<UserRepository>();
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
                    Builders<Users>.Filter.Eq(u => u.Role, UserRole.Admin)
                );
                return await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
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
    }
}
