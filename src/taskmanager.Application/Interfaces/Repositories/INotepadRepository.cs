using taskmanager.Application.DTOs.Common;
using taskmanager.Domain.Entities;

namespace taskmanager.Application.Interfaces.Repositories
{
    public interface INotepadRepository
    {
        Task<List<NotepadNote>> GetNotesByUserAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);

        Task<NotepadNote?> GetByIdAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);

        Task<NotepadNote> CreateAsync(LoggingProperties loggingProperties, NotepadNote note, CancellationToken cancellationToken = default);

        Task<NotepadNote> UpdateAsync(LoggingProperties loggingProperties, NotepadNote note, CancellationToken cancellationToken = default);

        Task<bool> DeleteAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);
    }
}
