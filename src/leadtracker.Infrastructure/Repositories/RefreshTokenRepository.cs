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

    public class RefreshTokenRepository : BaseRepository<RefreshToken>, IRefreshTokenRepository
    {
        public override string DbCollectionName => Constants.Collection.RefreshTokens;
        private readonly ILogger _logger;

        public RefreshTokenRepository(ILoggerProvider logger, IConfiguration configuration, IMongoClient client) : base(configuration, client)
        {
            _logger = logger.GetLogger<RefreshTokenRepository>();
        }

        /// <summary>
        /// Asynchronously inserts a new refresh token wrapped with performance tracking and diagnostics logging.
        /// </summary>
        public async Task CreateAsync(LoggingProperties loggingProperties, RefreshToken token, CancellationToken cancellationToken = default)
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

        /// <summary>
        /// Retrieves a refresh token by its token string wrapped with performance logging.
        /// </summary>
        public async Task<RefreshToken?> GetByTokenAsync(LoggingProperties loggingProperties, string token, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetByTokenAsync), watch.ElapsedMilliseconds);

                return await Collection.Find(x => x.Token == token).FirstOrDefaultAsync(cancellationToken);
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

        /// <summary>
        /// Deletes a refresh token by its token string wrapped with performance logging.
        /// </summary>
        public async Task DeleteByTokenAsync(LoggingProperties loggingProperties, string token, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(DeleteByTokenAsync), watch.ElapsedMilliseconds);

                await Collection.DeleteOneAsync(x => x.Token == token, cancellationToken: cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(DeleteByTokenAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(DeleteByTokenAsync), watch.ElapsedMilliseconds);
            }
        }
    }
}
