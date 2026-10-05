using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Domain.Entities;

namespace taskmanager.Application.Interfaces.Repositories
{
    public interface INotepadRepository
    {
        // 1. Creation
        Task<NotepadNote> CreateAsync(LoggingProperties loggingProperties, NotepadNote note, CancellationToken cancellationToken = default);

        // 2. Retrieval
        Task<List<NotepadNote>> GetNotesByUserAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);
        Task<NotepadNote?> GetByIdAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);
        Task<int> GetActiveCountByUserAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);

        // 3. Update
        Task<NotepadNote> UpdateAsync(LoggingProperties loggingProperties, NotepadNote note, CancellationToken cancellationToken = default);
        Task<bool> ReorderNotesAsync(LoggingProperties loggingProperties, string userId, List<ReorderNotepadItemDto> items, CancellationToken cancellationToken = default);

        // 4. Deletion
        Task<bool> DeleteAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);
    }
}
