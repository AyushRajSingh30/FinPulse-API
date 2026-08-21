using System.Diagnostics;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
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

    public class TimelineRepository : BaseRepository<TimelineEvent>, ITimelineRepository
    {
        public override string DbCollectionName => Constants.Collection.Timelines;
        private readonly ILogger _logger;

        public TimelineRepository(ILoggerProvider logger, IConfiguration configuration, IMongoClient client) : base(configuration, client)
        {
            _logger = logger.GetLogger<TimelineRepository>();
            DefineIndexes();
        }

        protected override void DefineIndexes()
        {
            try
            {
                var indexKeys = Builders<TimelineEvent>.IndexKeys;

                // 1. Compound index for standard query filters
                Collection.Indexes.CreateOne(new CreateIndexModel<TimelineEvent>(
                    indexKeys.Combine(
                        indexKeys.Ascending(t => t.CompanyId),
                        indexKeys.Ascending(t => t.CreatedBy),
                        indexKeys.Ascending(t => t.EntityType),
                        indexKeys.Descending(t => t.CreatedOn)
                    ),
                    new CreateIndexOptions { Name = "timeline_company_user_type_created_idx" }
                ));

                // 2. Single compound Text index for Full-Text Search
                Collection.Indexes.CreateOne(new CreateIndexModel<TimelineEvent>(
                    indexKeys.Combine(
                        indexKeys.Ascending(t => t.CompanyId),
                        indexKeys.Ascending(t => t.CreatedBy),
                        indexKeys.Text(t => t.Title),
                        indexKeys.Text(t => t.Description),
                        indexKeys.Text(t => t.EntityName),
                        indexKeys.Text(t => t.PerformedByName)
                    ),
                    new CreateIndexOptions { Name = "timeline_company_user_text_search_idx" }
                ));
            }
            catch
            {
                // Ignore index creation errors if already exists
            }
        }

        public async Task<TimelineEvent> CreateAsync(LoggingProperties loggingProperties, TimelineEvent timelineEvent, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(CreateAsync), watch.ElapsedMilliseconds);

                await Collection.InsertOneAsync(timelineEvent, cancellationToken: cancellationToken);
                return timelineEvent;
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

        public async Task<TimelineEvent?> GetByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetByIdAsync), watch.ElapsedMilliseconds);

                var filter = Builders<TimelineEvent>.Filter.Eq(t => t.Id, id);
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

        public async Task<(List<TimelineEvent> Items, long TotalCount)> GetTimelineAsync(LoggingProperties loggingProperties, TimelineFilterDto filter, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetTimelineAsync), watch.ElapsedMilliseconds);

                var combinedFilter = Filter.Timeline.BuildFilter(filter, loggingProperties);

                var totalCount = await Collection.CountDocumentsAsync(combinedFilter, cancellationToken: cancellationToken);

                var pageIndex = filter.PageIndex <= 0 ? 1 : filter.PageIndex;
                var pageSize = filter.PageSize <= 0 ? 50 : filter.PageSize;

                var sort = Builders<TimelineEvent>.Sort.Descending(t => t.CreatedOn);

                var items = await Collection.Find(combinedFilter)
                    .Sort(sort)
                    .Skip((pageIndex - 1) * pageSize)
                    .Limit(pageSize)
                    .ToListAsync(cancellationToken);

                return (items, totalCount);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetTimelineAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetTimelineAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<bool> DeleteAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(DeleteAsync), watch.ElapsedMilliseconds);

                var filter = Builders<TimelineEvent>.Filter.Eq(t => t.Id, id);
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
