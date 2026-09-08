using System.Diagnostics;
using System.Text.RegularExpressions;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using taskmanager.Domain.Entities;
using Microsoft.Extensions.Configuration;
using MongoDB.Bson;
using MongoDB.Driver;
using taskmanager.Infrastructure.Filter;
using TaskStatus = taskmanager.Domain.Enums.TaskStatus;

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
                    builder.Eq(l => l.CreatedBy, loggingProperties.UserID),
                    builder.Ne(l => l.IsArchived, true)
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
                    builder.Regex(l => l.Name, new BsonRegularExpression($"^{Regex.Escape(name.Trim())}$", "i")),
                    builder.Ne(l => l.IsArchived, true)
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

        public async Task<(List<LabelResponseDto> Items, long TotalCount)> GetLabelsAsync(LoggingProperties loggingProperties, LabelFilterDto filter, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetLabelsAsync), watch.ElapsedMilliseconds);

                filter ??= new LabelFilterDto();

                var combinedFilter = Label.BuildFilter(loggingProperties, filter);
                var sort = Builders<LabelItem>.Sort
                    .Descending(l => l.IsPinned)
                    .Descending(l => l.CreatedOn);

                var totalCount = await Collection.CountDocumentsAsync(combinedFilter, cancellationToken: cancellationToken);

                var items = await Collection.Aggregate()
                    .Match(combinedFilter)
                    .Sort(sort)
                    .Skip((filter.PageNumber - 1) * filter.PageSize)
                    .Limit(filter.PageSize)
                    .AppendStage<BsonDocument>(new BsonDocument("$lookup", new BsonDocument
                    {
                        { "from", Constants.Collection.Tasks },
                        { "let", new BsonDocument
                            {
                                { "labelId", "$_id" },
                                { "labelIdStr", new BsonDocument("$toString", "$_id") }
                            }
                        },
                        { "pipeline", new BsonArray
                            {
                                new BsonDocument("$match", new BsonDocument("$expr", new BsonDocument("$or", new BsonArray
                                {
                                    new BsonDocument("$in", new BsonArray { "$$labelId", new BsonDocument("$ifNull", new BsonArray { "$labels", new BsonArray() }) }),
                                    new BsonDocument("$in", new BsonArray { "$$labelIdStr", new BsonDocument("$ifNull", new BsonArray { "$labels", new BsonArray() }) })
                                }))),
                                new BsonDocument("$group", new BsonDocument
                                {
                                    { "_id", BsonNull.Value },
                                    { "total", new BsonDocument("$sum", 1) },
                                    { "completed", new BsonDocument("$sum", new BsonDocument("$cond", new BsonArray
                                        {
                                            new BsonDocument("$or", new BsonArray
                                            {
                                                new BsonDocument("$eq", new BsonArray { "$status", (int)TaskStatus.Completed }),
                                                new BsonDocument("$eq", new BsonArray { "$status", TaskStatus.Completed.ToString() })
                                            }),
                                            1,
                                            0
                                        }))
                                    },
                                    { "active", new BsonDocument("$sum", new BsonDocument("$cond", new BsonArray
                                        {
                                            new BsonDocument("$and", new BsonArray
                                            {
                                                new BsonDocument("$ne", new BsonArray { "$status", (int)TaskStatus.Completed }),
                                                new BsonDocument("$ne", new BsonArray { "$status", TaskStatus.Completed.ToString() })
                                            }),
                                            1,
                                            0
                                        }))
                                    }
                                })
                            }
                        },
                        { "as", "taskStats" }
                    }))
                    .AppendStage<BsonDocument>(new BsonDocument("$addFields", new BsonDocument("stats", new BsonDocument("$arrayElemAt", new BsonArray { "$taskStats", 0 }))))
                    .Project<LabelResponseDto>(new BsonDocument
                    {
                        { "_id", new BsonDocument("$toString", "$_id") },
                        { "name", 1 },
                        { "color", 1 },
                        { "isPinned", new BsonDocument("$ifNull", new BsonArray { "$isPinned", false }) },
                        { "isArchived", new BsonDocument("$ifNull", new BsonArray { "$isArchived", false }) },
                        { "createdOn", 1 },
                        { "modifiedOn", 1 },
                        { "totalTasks", new BsonDocument("$ifNull", new BsonArray { "$stats.total", 0 }) },
                        { "activeTasks", new BsonDocument("$ifNull", new BsonArray { "$stats.active", 0 }) },
                        { "completedTasks", new BsonDocument("$ifNull", new BsonArray { "$stats.completed", 0 }) }
                    })
                    .ToListAsync(cancellationToken);

                return (items, totalCount);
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
