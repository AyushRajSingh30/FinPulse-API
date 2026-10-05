using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using taskmanager.Domain.Entities;
using NotepadFilter = taskmanager.Infrastructure.Filter.Notepad;

namespace taskmanager.Infrastructure.Repositories
{
    using ILogger = Serilog.ILogger;

    public class NotepadRepository : BaseRepository<NotepadNote>, INotepadRepository
    {
        public override string DbCollectionName => Constants.Collection.NotepadNotes;
        private readonly ILogger _logger;

        // 1. Constructors / Initialization
        public NotepadRepository(ILoggerProvider logger, IConfiguration configuration, IMongoClient client) : base(configuration, client)
        {
            _logger = logger.GetLogger<NotepadRepository>();
            DefineIndexes();
        }

        protected override void DefineIndexes()
        {
            try
            {
                var indexKeys = Builders<NotepadNote>.IndexKeys;
                Collection.Indexes.CreateOne(new CreateIndexModel<NotepadNote>(
                    indexKeys.Combine(
                        indexKeys.Ascending(n => n.UserId),
                        indexKeys.Ascending(n => n.Order)
                    ),
                    new CreateIndexOptions { Name = "notepad_user_order_idx" }
                ));
            }
            catch
            {
                // Ignore index creation errors if already exists
            }
        }

        // 2. Creation
        public async Task<NotepadNote> CreateAsync(LoggingProperties loggingProperties, NotepadNote note, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(CreateAsync), watch.ElapsedMilliseconds);

                note.CreatedOn = DateTime.UtcNow;
                note.ModifiedOn = DateTime.UtcNow;

                await Collection.InsertOneAsync(note, cancellationToken: cancellationToken);
                return note;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(CreateAsync), watch.ElapsedMilliseconds);
            }
        }

        // 3. Retrieval
        public async Task<List<NotepadNote>> GetNotesByUserAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetNotesByUserAsync), watch.ElapsedMilliseconds);

                var filter = NotepadFilter.BuildUserNotesFilter(userId);

                var notes = await Collection.Find(filter)
                    .SortBy(n => n.Order)
                    .ThenByDescending(n => n.ModifiedOn)
                    .ToListAsync(cancellationToken);

                return notes;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetNotesByUserAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<NotepadNote?> GetByIdAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetByIdAsync), watch.ElapsedMilliseconds);

                var filter = NotepadFilter.BuildSingleNoteFilter(id, userId);

                return await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetByIdAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<int> GetActiveCountByUserAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetActiveCountByUserAsync), watch.ElapsedMilliseconds);

                var filter = NotepadFilter.BuildUserNotesFilter(userId);

                var count = await Collection.CountDocumentsAsync(filter, cancellationToken: cancellationToken);
                return (int)count;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetActiveCountByUserAsync), watch.ElapsedMilliseconds);
            }
        }

        // 4. Update
        public async Task<NotepadNote> UpdateAsync(LoggingProperties loggingProperties, NotepadNote note, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(UpdateAsync), watch.ElapsedMilliseconds);

                note.ModifiedOn = DateTime.UtcNow;

                var filter = NotepadFilter.BuildNoteUpdateFilter(note.Id, note.UserId);

                await Collection.ReplaceOneAsync(filter, note, cancellationToken: cancellationToken);
                return note;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(UpdateAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<bool> ReorderNotesAsync(LoggingProperties loggingProperties, string userId, List<ReorderNotepadItemDto> items, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(ReorderNotesAsync), watch.ElapsedMilliseconds);

                if (items == null || items.Count == 0) return true;

                var writes = items.Select(item =>
                {
                    var filter = NotepadFilter.BuildNoteUpdateFilter(item.Id, userId);
                    var update = Builders<NotepadNote>.Update
                        .Set(n => n.Order, item.Order)
                        .Set(n => n.ModifiedOn, DateTime.UtcNow)
                        .Set(n => n.ModifiedBy, userId);
                    return new UpdateOneModel<NotepadNote>(filter, update);
                }).ToList();

                var result = await Collection.BulkWriteAsync(writes, cancellationToken: cancellationToken);
                return result.IsAcknowledged;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(ReorderNotesAsync), watch.ElapsedMilliseconds);
            }
        }

        // 5. Deletion (Soft Delete via Filter)
        public async Task<bool> DeleteAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(DeleteAsync), watch.ElapsedMilliseconds);

                var filter = NotepadFilter.BuildSingleNoteFilter(id, userId);

                var update = Builders<NotepadNote>.Update
                    .Set(n => n.IsArchived, true)
                    .Set(n => n.ModifiedBy, userId)
                    .Set(n => n.ModifiedOn, DateTime.UtcNow);

                var result = await Collection.UpdateOneAsync(filter, update, cancellationToken: cancellationToken);
                return result.ModifiedCount > 0;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(DeleteAsync), watch.ElapsedMilliseconds);
            }
        }
    }
}
