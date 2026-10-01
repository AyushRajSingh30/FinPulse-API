using System.Diagnostics;
using AutoMapper;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Entities;
using taskmanager.Domain.Exceptions;

namespace taskmanager.Application.Services
{
    using ILogger = Serilog.ILogger;

    public class NotepadService : INotepadService
    {
        private readonly INotepadRepository _notepadRepository;
        private readonly IMapper _mapper;
        private readonly ILogger _logger;

        public NotepadService(INotepadRepository notepadRepository, IMapper mapper, ILoggerProvider loggerProvider)
        {
            _notepadRepository = notepadRepository;
            _mapper = mapper;
            _logger = loggerProvider.GetLogger<NotepadService>();
        }

        public async Task<List<NotepadNoteDto>> GetNotesAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetNotesAsync), watch.ElapsedMilliseconds);

                var notes = await _notepadRepository.GetNotesByUserAsync(loggingProperties, loggingProperties.UserID, cancellationToken);
                return _mapper.Map<List<NotepadNoteDto>>(notes);
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetNotesAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<NotepadNoteDto?> GetNoteByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetNoteByIdAsync), watch.ElapsedMilliseconds);

                var note = await _notepadRepository.GetByIdAsync(loggingProperties, id, loggingProperties.UserID, cancellationToken);
                return note == null ? null : _mapper.Map<NotepadNoteDto>(note);
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetNoteByIdAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<NotepadNoteDto> CreateNoteAsync(LoggingProperties loggingProperties, CreateNotepadNoteDto dto, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(CreateNoteAsync), watch.ElapsedMilliseconds);

                var note = new NotepadNote
                {
                    UserId = loggingProperties.UserID,
                    Title = string.IsNullOrWhiteSpace(dto.Title) ? "Untitled.txt" : dto.Title.Trim(),
                    Content = dto.Content ?? string.Empty,
                    Order = dto.Order,
                    CreatedBy = loggingProperties.UserID,
                    ModifiedBy = loggingProperties.UserID,
                    CreatedOn = DateTime.UtcNow,
                    ModifiedOn = DateTime.UtcNow
                };

                var created = await _notepadRepository.CreateAsync(loggingProperties, note, cancellationToken);
                return _mapper.Map<NotepadNoteDto>(created);
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(CreateNoteAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<NotepadNoteDto> UpdateNoteAsync(LoggingProperties loggingProperties, string id, UpdateNotepadNoteDto dto, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(UpdateNoteAsync), watch.ElapsedMilliseconds);

                var note = await _notepadRepository.GetByIdAsync(loggingProperties, id, loggingProperties.UserID, cancellationToken);
                if (note == null)
                {
                    throw AppException.NotFound("Note not found or you do not have permission to access it.");
                }

                if (dto.Title != null)
                {
                    note.Title = string.IsNullOrWhiteSpace(dto.Title) ? "Untitled.txt" : dto.Title.Trim();
                }

                if (dto.Content != null)
                {
                    note.Content = dto.Content;
                }

                if (dto.Order.HasValue)
                {
                    note.Order = dto.Order.Value;
                }

                note.ModifiedBy = loggingProperties.UserID;
                note.ModifiedOn = DateTime.UtcNow;

                var updated = await _notepadRepository.UpdateAsync(loggingProperties, note, cancellationToken);
                return _mapper.Map<NotepadNoteDto>(updated);
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(UpdateNoteAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<bool> DeleteNoteAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(DeleteNoteAsync), watch.ElapsedMilliseconds);

                return await _notepadRepository.DeleteAsync(loggingProperties, id, loggingProperties.UserID, cancellationToken);
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(DeleteNoteAsync), watch.ElapsedMilliseconds);
            }
        }
    }
}
