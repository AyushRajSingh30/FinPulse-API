using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;

namespace taskmanager.Application.Interfaces.Services
{
    public interface INotepadService
    {
        Task<List<NotepadNoteDto>> GetNotesAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default);

        Task<NotepadNoteDto?> GetNoteByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        Task<NotepadNoteDto> CreateNoteAsync(LoggingProperties loggingProperties, CreateNotepadNoteDto dto, CancellationToken cancellationToken = default);

        Task<NotepadNoteDto> UpdateNoteAsync(LoggingProperties loggingProperties, string id, UpdateNotepadNoteDto dto, CancellationToken cancellationToken = default);

        Task<bool> DeleteNoteAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
    }
}
