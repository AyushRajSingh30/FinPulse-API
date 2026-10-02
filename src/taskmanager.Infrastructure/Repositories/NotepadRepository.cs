using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using taskmanager.Domain.Entities;

namespace taskmanager.Infrastructure.Repositories
{
    using ILogger = Serilog.ILogger;

    public class NotepadRepository : BaseRepository<NotepadNote>, INotepadRepository
    {
        public override string DbCollectionName => Constants.Collection.NotepadNotes;
        private readonly ILogger _logger;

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

        public async Task<List<NotepadNote>> GetNotesByUserAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetNotesByUserAsync), watch.ElapsedMilliseconds);

                var filter = Builders<NotepadNote>.Filter.And(
                    Builders<NotepadNote>.Filter.Eq(n => n.UserId, userId),
                    Builders<NotepadNote>.Filter.Eq(n => n.IsArchived, false)
                );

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

                var filter = Builders<NotepadNote>.Filter.And(
                    Builders<NotepadNote>.Filter.Eq(n => n.Id, id),
                    Builders<NotepadNote>.Filter.Eq(n => n.UserId, userId),
                    Builders<NotepadNote>.Filter.Eq(n => n.IsArchived, false)
                );

                return await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetByIdAsync), watch.ElapsedMilliseconds);
            }
        }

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

        public async Task<NotepadNote> UpdateAsync(LoggingProperties loggingProperties, NotepadNote note, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(UpdateAsync), watch.ElapsedMilliseconds);

                note.ModifiedOn = DateTime.UtcNow;

                var filter = Builders<NotepadNote>.Filter.And(
                    Builders<NotepadNote>.Filter.Eq(n => n.Id, note.Id),
                    Builders<NotepadNote>.Filter.Eq(n => n.UserId, note.UserId)
                );

                await Collection.ReplaceOneAsync(filter, note, cancellationToken: cancellationToken);
                return note;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(UpdateAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<bool> DeleteAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(DeleteAsync), watch.ElapsedMilliseconds);

                var filter = Builders<NotepadNote>.Filter.And(
                    Builders<NotepadNote>.Filter.Eq(n => n.Id, id),
                    Builders<NotepadNote>.Filter.Eq(n => n.UserId, userId)
                );

                var result = await Collection.DeleteOneAsync(filter, cancellationToken);
                return result.DeletedCount > 0;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(DeleteAsync), watch.ElapsedMilliseconds);
            }
        }
    }
}
