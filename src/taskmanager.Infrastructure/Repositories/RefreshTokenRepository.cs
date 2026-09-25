using taskmanager.Application.DTOs.Common;
using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using taskmanager.Domain.Entities;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using System.Diagnostics;
using FilterHelper = taskmanager.Infrastructure.Filter.RefreshToken;

namespace taskmanager.Infrastructure.Repositories
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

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

                var filter = FilterHelper.BuildTokenFilter(token);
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

                var filter = FilterHelper.BuildTokenFilter(token);
                await Collection.DeleteOneAsync(filter, cancellationToken: cancellationToken);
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
