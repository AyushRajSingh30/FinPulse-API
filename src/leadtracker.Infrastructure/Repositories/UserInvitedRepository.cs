using leadtracker.Application.DTOs.Common;
using leadtracker.Application.Interfaces.Repositories;
using leadtracker.Application.Interfaces.Services;
using leadtracker.Application.Logging;
using leadtracker.Domain.Common;
using leadtracker.Domain.Entities;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using System.Diagnostics;

namespace leadtracker.Infrastructure.Repositories
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = leadtracker.Application.Interfaces.Services.ILoggerProvider;

    public class UserInvitedRepository : BaseRepository<UserInvited>, IUserInvitedRepository
    {
        public override string DbCollectionName => Constants.Collection.UserInvited;
        private readonly ILogger _logger;

        public UserInvitedRepository(ILoggerProvider logger, IConfiguration configuration, IMongoClient client) : base(configuration, client)
        {
            _logger = logger.GetLogger<UserInvitedRepository>();
        }

        public async Task CreateAsync(LoggingProperties loggingProperties, UserInvited userInvited, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(CreateAsync), watch.ElapsedMilliseconds);

                if (!string.IsNullOrEmpty(userInvited.Email))
                {
                    userInvited.Email = userInvited.Email.Trim().ToLowerInvariant();
                }

                await Collection.InsertOneAsync(userInvited, cancellationToken: cancellationToken);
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

        public async Task<UserInvited?> GetByTokenAsync(LoggingProperties loggingProperties, string token, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetByTokenAsync), watch.ElapsedMilliseconds);

                var filter = Builders<UserInvited>.Filter.Eq(u => u.Token, token);
                return await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(GetByTokenAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(GetByTokenAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<UserInvited?> GetByEmailAsync(LoggingProperties loggingProperties, string email, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetByEmailAsync), watch.ElapsedMilliseconds);

                var normalizedEmail = email?.Trim().ToLowerInvariant() ?? string.Empty;
                var filter = Builders<UserInvited>.Filter.Eq(u => u.Email, normalizedEmail);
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

        public async Task UpdateAsync(LoggingProperties loggingProperties, UserInvited userInvited, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(UpdateAsync), watch.ElapsedMilliseconds);

                if (!string.IsNullOrEmpty(userInvited.Email))
                {
                    userInvited.Email = userInvited.Email.Trim().ToLowerInvariant();
                }

                var filter = Builders<UserInvited>.Filter.Eq(u => u.Id, userInvited.Id);
                await Collection.ReplaceOneAsync(filter, userInvited, cancellationToken: cancellationToken);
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

        public async Task DeleteAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(DeleteAsync), watch.ElapsedMilliseconds);

                var filter = Builders<UserInvited>.Filter.Eq(u => u.Id, id);
                await Collection.DeleteOneAsync(filter, cancellationToken: cancellationToken);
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
