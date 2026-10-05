using MongoDB.Driver;
using taskmanager.Domain.Entities;

namespace taskmanager.Infrastructure.Filter
{
    public static class Notepad
    {
        public static FilterDefinition<NotepadNote> BuildUserNotesFilter(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            var builder = Builders<NotepadNote>.Filter;
            return builder.And(
                builder.Eq(n => n.UserId, userId),
                builder.Eq(n => n.IsArchived, false)
            );
        }

        public static FilterDefinition<NotepadNote> BuildSingleNoteFilter(string id, string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            var builder = Builders<NotepadNote>.Filter;
            return builder.And(
                builder.Eq(n => n.Id, id),
                builder.Eq(n => n.UserId, userId),
                builder.Eq(n => n.IsArchived, false)
            );
        }

        public static FilterDefinition<NotepadNote> BuildNoteUpdateFilter(string id, string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            var builder = Builders<NotepadNote>.Filter;
            return builder.And(
                builder.Eq(n => n.Id, id),
                builder.Eq(n => n.UserId, userId)
            );
        }
    }
}
