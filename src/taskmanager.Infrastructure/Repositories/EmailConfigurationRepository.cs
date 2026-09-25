using System.Diagnostics;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using taskmanager.Domain.Entities;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;

namespace taskmanager.Infrastructure.Repositories
{
    using ILogger = Serilog.ILogger;

    public class EmailConfigurationRepository : BaseRepository<EmailConfiguration>, IEmailConfigurationRepository
    {
        public override string DbCollectionName => Constants.Collection.EmailConfigurations;
        private readonly ILogger _logger;
        private readonly IConfiguration _configuration;

        public EmailConfigurationRepository(ILoggerProvider logger, IConfiguration configuration, IMongoClient client) : base(configuration, client)
        {
            _logger = logger.GetLogger<EmailConfigurationRepository>();
            _configuration = configuration;
            DefineIndexes();
        }

        protected override void DefineIndexes()
        {
            try
            {
                var indexKeys = Builders<EmailConfiguration>.IndexKeys;
                Collection.Indexes.CreateOne(new CreateIndexModel<EmailConfiguration>(
                    indexKeys.Ascending(e => e.CompanyId),
                    new CreateIndexOptions { Name = "email_config_company_idx", Unique = false }
                ));
            }
            catch
            {
                // Ignore index creation errors if index already exists
            }
        }

        public async Task<EmailConfiguration?> GetByCompanyIdAsync(LoggingProperties loggingProperties, string companyId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetByCompanyIdAsync), watch.ElapsedMilliseconds);

                var filter = Builders<EmailConfiguration>.Filter.Eq(e => e.CompanyId, companyId);
                return await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetByCompanyIdAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetByCompanyIdAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<EmailConfiguration?> GetGlobalOrSuperAdminConfigAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetGlobalOrSuperAdminConfigAsync), watch.ElapsedMilliseconds);

                var externalCompanyId = _configuration[Constants.SystemUsers.ExternalCompanyId];
                var externalUser = _configuration[Constants.SystemUsers.ExternalUser];

                var filter = Builders<EmailConfiguration>.Filter.And(
                    Builders<EmailConfiguration>.Filter.Eq(e => e.CompanyId, externalCompanyId),
                    Builders<EmailConfiguration>.Filter.Eq(e => e.CreatedBy, externalUser)
                );

                return await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetGlobalOrSuperAdminConfigAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetGlobalOrSuperAdminConfigAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<EmailConfiguration?> GetEffectiveConfigAsync(LoggingProperties loggingProperties, string? companyId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetEffectiveConfigAsync), watch.ElapsedMilliseconds);

                if (!string.IsNullOrWhiteSpace(companyId))
                {
                    var companyConfig = await GetByCompanyIdAsync(loggingProperties, companyId, cancellationToken);
                    if (companyConfig != null && companyConfig.IsEnabled)
                    {
                        return companyConfig;
                    }
                }

                // Fallback to SuperAdmin / Global configuration
                var globalConfig = await GetGlobalOrSuperAdminConfigAsync(loggingProperties, cancellationToken);
                if (globalConfig != null && globalConfig.IsEnabled)
                {
                    return globalConfig;
                }

                return null;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetEffectiveConfigAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetEffectiveConfigAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<EmailConfiguration?> GetByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetByIdAsync), watch.ElapsedMilliseconds);

                var filter = Builders<EmailConfiguration>.Filter.Eq(e => e.Id, id);
                return await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetByIdAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetByIdAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task CreateAsync(LoggingProperties loggingProperties, EmailConfiguration configuration, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(CreateAsync), watch.ElapsedMilliseconds);
                await Collection.InsertOneAsync(configuration, cancellationToken: cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(CreateAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(CreateAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task UpdateAsync(LoggingProperties loggingProperties, EmailConfiguration configuration, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(UpdateAsync), watch.ElapsedMilliseconds);
                var filter = Builders<EmailConfiguration>.Filter.Eq(e => e.Id, configuration.Id);
                await Collection.ReplaceOneAsync(filter, configuration, cancellationToken: cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(UpdateAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(UpdateAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<bool> DeleteAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(DeleteAsync), watch.ElapsedMilliseconds);
                var filter = Builders<EmailConfiguration>.Filter.Eq(e => e.Id, id);
                var result = await Collection.DeleteOneAsync(filter, cancellationToken);
                return result.DeletedCount > 0;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(DeleteAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(DeleteAsync), watch.ElapsedMilliseconds);
            }
        }
    }
}
