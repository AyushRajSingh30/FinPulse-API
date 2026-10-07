using taskmanager.Application.DTOs.Common;
using taskmanager.Application.Interfaces.Repositories;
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

    public class McpAccessTokenRepository : BaseRepository<McpAccessToken>, IMcpAccessTokenRepository
    {
        public override string DbCollectionName => Constants.Collection.McpAccessTokens;
        private readonly ILogger _logger;

        public McpAccessTokenRepository(ILoggerProvider logger, IConfiguration configuration, IMongoClient client) : base(configuration, client)
        {
            _logger = logger.GetLogger<McpAccessTokenRepository>();
        }

        public async Task CreateAsync(LoggingProperties loggingProperties, McpAccessToken token, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(CreateAsync), watch.ElapsedMilliseconds);

                await Collection.InsertOneAsync(token, cancellationToken: cancellationToken);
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

        public async Task<McpAccessToken?> GetByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetByIdAsync), watch.ElapsedMilliseconds);

                var filter = Builders<McpAccessToken>.Filter.Eq(x => x.Id, id);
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

        public async Task<McpAccessToken?> GetByTokenHashAsync(LoggingProperties loggingProperties, string tokenHash, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetByTokenHashAsync), watch.ElapsedMilliseconds);

                var filter = Builders<McpAccessToken>.Filter.Eq(x => x.TokenHash, tokenHash);
                return await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(GetByTokenHashAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(GetByTokenHashAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<List<McpAccessToken>> GetByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetByUserIdAsync), watch.ElapsedMilliseconds);

                var filter = Builders<McpAccessToken>.Filter.Eq(x => x.UserId, userId);
                var sort = Builders<McpAccessToken>.Sort.Descending(x => x.CreatedOn);
                return await Collection.Find(filter).Sort(sort).ToListAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(GetByUserIdAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(GetByUserIdAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<bool> RevokeAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(RevokeAsync), watch.ElapsedMilliseconds);

                var filter = Builders<McpAccessToken>.Filter.And(
                    Builders<McpAccessToken>.Filter.Eq(x => x.Id, id),
                    Builders<McpAccessToken>.Filter.Eq(x => x.UserId, userId)
                );

                var update = Builders<McpAccessToken>.Update
                    .Set(x => x.IsRevoked, true)
                    .Set(x => x.ModifiedOn, DateTime.UtcNow)
                    .Set(x => x.ModifiedBy, userId);

                var result = await Collection.UpdateOneAsync(filter, update, cancellationToken: cancellationToken);
                return result.ModifiedCount > 0;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(RevokeAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(RevokeAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task UpdateLastUsedAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(UpdateLastUsedAsync), watch.ElapsedMilliseconds);

                var filter = Builders<McpAccessToken>.Filter.Eq(x => x.Id, id);
                var update = Builders<McpAccessToken>.Update.Set(x => x.LastUsedAt, DateTime.UtcNow);

                await Collection.UpdateOneAsync(filter, update, cancellationToken: cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(UpdateLastUsedAsync), ex.Message);
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(UpdateLastUsedAsync), watch.ElapsedMilliseconds);
            }
        }
    }
}
