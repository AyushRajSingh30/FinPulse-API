using taskmanager.Application.DTOs.Common;
using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using taskmanager.Domain.Entities;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using System.Diagnostics;

namespace taskmanager.Infrastructure.Repositories
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

    public class UserOtpRepository : BaseRepository<UserOtp>, IUserOtpRepository
    {
        public override string DbCollectionName => Constants.Collection.UserOtps;
        private readonly ILogger _logger;

        public UserOtpRepository(ILoggerProvider logger, IConfiguration configuration, IMongoClient client) : base(configuration, client)
        {
            _logger = logger.GetLogger<UserOtpRepository>();
        }

        /// <summary>
        /// Inserts a new OTP record wrapped with performance tracking and diagnostics logging.
        /// </summary>
        public async Task CreateAsync(LoggingProperties loggingProperties, UserOtp userOtp, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(CreateAsync), watch.ElapsedMilliseconds);

                if (!string.IsNullOrEmpty(userOtp.Email))
                {
                    userOtp.Email = userOtp.Email.Trim().ToLowerInvariant();
                }

                await Collection.InsertOneAsync(userOtp, cancellationToken: cancellationToken);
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
        /// Gets the latest active, unused, unexpired OTP for a user ID wrapped with performance logging.
        /// </summary>
        public async Task<UserOtp?> GetActiveOtpByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetActiveOtpByUserIdAsync), watch.ElapsedMilliseconds);

                return await Collection
                    .Find(x => x.UserId == userId && !x.IsUsed && x.OtpExpiry > DateTime.UtcNow)
                    .SortByDescending(x => x.OtpExpiry)
                    .FirstOrDefaultAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(GetActiveOtpByUserIdAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(GetActiveOtpByUserIdAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Replaces/updates an existing OTP record wrapped with performance logging.
        /// </summary>
        public async Task UpdateAsync(LoggingProperties loggingProperties, UserOtp userOtp, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(UpdateAsync), watch.ElapsedMilliseconds);

                await Collection.ReplaceOneAsync(x => x.Id == userOtp.Id, userOtp, cancellationToken: cancellationToken);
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
        /// Deletes all OTP records linked to a user ID wrapped with performance logging.
        /// </summary>
        public async Task DeleteByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(DeleteByUserIdAsync), watch.ElapsedMilliseconds);

                await Collection.DeleteManyAsync(x => x.UserId == userId, cancellationToken: cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(DeleteByUserIdAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(DeleteByUserIdAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Deletes a specific OTP record by its identifier wrapped with performance logging.
        /// </summary>
        public async Task DeleteAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(DeleteAsync), watch.ElapsedMilliseconds);

                await Collection.DeleteOneAsync(x => x.Id == id, cancellationToken: cancellationToken);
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
