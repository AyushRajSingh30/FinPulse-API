using System.Diagnostics;
using System.Text.RegularExpressions;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using taskmanager.Domain.Entities;
using Microsoft.Extensions.Configuration;
using MongoDB.Bson;
using MongoDB.Driver;

namespace taskmanager.Infrastructure.Repositories
{
    using ILogger = Serilog.ILogger;

    public class LabelRepository : BaseRepository<LabelItem>, ILabelRepository
    {
        public override string DbCollectionName => Constants.Collection.Labels;
        private readonly ILogger _logger;

        public LabelRepository(ILoggerProvider logger, IConfiguration configuration, IMongoClient client) : base(configuration, client)
        {
            _logger = logger.GetLogger<LabelRepository>();
            DefineIndexes();
        }

        protected override void DefineIndexes()
        {
            try
            {
                var indexKeys = Builders<LabelItem>.IndexKeys;

                // Unique index per company/user on label Name
                Collection.Indexes.CreateOne(new CreateIndexModel<LabelItem>(
                    indexKeys.Combine(
                        indexKeys.Ascending(l => l.CompanyId),
                        indexKeys.Ascending(l => l.CreatedBy),
                        indexKeys.Ascending(l => l.Name)
                    ),
                    new CreateIndexOptions { Name = "label_company_user_name_idx" }
                ));
            }
            catch
            {
                // Ignore index creation errors if already exists
            }
        }

        public async Task<LabelItem> CreateAsync(LoggingProperties loggingProperties, LabelItem label, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(CreateAsync), watch.ElapsedMilliseconds);

                await Collection.InsertOneAsync(label, cancellationToken: cancellationToken);
                return label;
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

        public async Task<LabelItem?> GetByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetByIdAsync), watch.ElapsedMilliseconds);

                var builder = Builders<LabelItem>.Filter;
                var filter = builder.And(
                    builder.Eq(l => l.Id, id),
                    builder.Eq(l => l.CreatedBy, loggingProperties.UserID)
                );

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

        public async Task<LabelItem?> GetByNameAsync(LoggingProperties loggingProperties, string name, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetByNameAsync), watch.ElapsedMilliseconds);

                var builder = Builders<LabelItem>.Filter;
                var filter = builder.And(
                    builder.Eq(l => l.CreatedBy, loggingProperties.UserID),
                    builder.Regex(l => l.Name, new BsonRegularExpression($"^{Regex.Escape(name.Trim())}$", "i"))
                );

                return await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetByNameAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetByNameAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<List<LabelItem>> GetLabelsAsync(LoggingProperties loggingProperties, LabelFilterDto filter, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetLabelsAsync), watch.ElapsedMilliseconds);

                var builder = Builders<LabelItem>.Filter;
                var filters = new List<FilterDefinition<LabelItem>>
                {
                    builder.Eq(l => l.CreatedBy, loggingProperties.UserID)
                };

                if (!string.IsNullOrWhiteSpace(loggingProperties.CompanyId))
                {
                    filters.Add(builder.Eq(l => l.CompanyId, loggingProperties.CompanyId));
                }

                if (!string.IsNullOrWhiteSpace(filter?.SearchQuery))
                {
                    filters.Add(builder.Regex(l => l.Name, new BsonRegularExpression(filter.SearchQuery, "i")));
                }

                var combinedFilter = builder.And(filters);
                var sort = Builders<LabelItem>.Sort.Ascending(l => l.Name);

                return await Collection.Find(combinedFilter).Sort(sort).ToListAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetLabelsAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetLabelsAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<LabelItem> UpdateAsync(LoggingProperties loggingProperties, LabelItem label, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(UpdateAsync), watch.ElapsedMilliseconds);

                var filter = Builders<LabelItem>.Filter.Eq(l => l.Id, label.Id);
                await Collection.ReplaceOneAsync(filter, label, cancellationToken: cancellationToken);
                return label;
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

                var filter = Builders<LabelItem>.Filter.Eq(l => l.Id, id);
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
