using System.Diagnostics;
using System.Net;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using taskmanager.Api.Authorization.Attributes;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using taskmanager.Domain.Exceptions;

namespace taskmanager.Api.Controllers
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/v{version:apiVersion}/[controller]")]
    [Authorize]
    public class NotepadController : BaseController
    {
        private readonly INotepadService _notepadService;
        private readonly ILogger _logger;

        // 1. Constructors / Initialization
        public NotepadController(ILoggerProvider loggerHelper, INotepadService notepadService)
        {
            _notepadService = notepadService;
            _logger = loggerHelper.GetLogger<NotepadController>();
        }

        // 2. Creation
        /// <summary>
        /// Creates a new note tab.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreateNote([FromBody] CreateNotepadNoteDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { dto.Title }, _logger, nameof(CreateNote), watch);

                var note = await _notepadService.CreateNoteAsync(loggingProperties, dto, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.Created;
                response.Message = AppMessage.NotepadNoteCreateSuccess;
                response.Data = note;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(CreateNote), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(CreateNote), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(CreateNote), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        // 3. Retrieval
        /// <summary>
        /// Retrieves all notepad tabs/notes for the authenticated user.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetNotes(CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, null, _logger, nameof(GetNotes), watch);

                var notes = await _notepadService.GetNotesAsync(loggingProperties, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.NotepadNotesFetchSuccess;
                response.Data = notes;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetNotes), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetNotes), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetNotes), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Retrieves a specific note by ID.
        /// </summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetNoteById(string id, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { id }, _logger, nameof(GetNoteById), watch);

                var note = await _notepadService.GetNoteByIdAsync(loggingProperties, id, cancellationToken);
                if (note == null)
                {
                    throw AppException.NotFound(AppMessage.NotepadNoteNotFound);
                }

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.NotepadNoteFetchSuccess;
                response.Data = note;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetNoteById), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetNoteById), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetNoteById), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        // 4. Update
        /// <summary>
        /// Updates an existing note tab (auto-save, title rename, sequence order).
        /// </summary>
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateNote(string id, [FromBody] UpdateNotepadNoteDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { id, dto.Title }, _logger, nameof(UpdateNote), watch);

                var note = await _notepadService.UpdateNoteAsync(loggingProperties, id, dto, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.NotepadNoteUpdateSuccess;
                response.Data = note;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(UpdateNote), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(UpdateNote), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(UpdateNote), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Updates the display sequence order of notes.
        /// </summary>
        [HttpPut("reorder")]
        public async Task<IActionResult> ReorderNotes([FromBody] ReorderNotepadNotesDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { Count = dto?.Items?.Count }, _logger, nameof(ReorderNotes), watch);

                var success = await _notepadService.ReorderNotesAsync(loggingProperties, dto ?? new ReorderNotepadNotesDto(), cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.NotepadNotesReorderSuccess;
                response.Data = success;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(ReorderNotes), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(ReorderNotes), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(ReorderNotes), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        // 5. Deletion
        /// <summary>
        /// Deletes a note tab by ID.
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteNote(string id, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { id }, _logger, nameof(DeleteNote), watch);

                var success = await _notepadService.DeleteNoteAsync(loggingProperties, id, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.NotepadNoteDeleteSuccess;
                response.Data = success;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(DeleteNote), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(DeleteNote), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(DeleteNote), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }
    }
}
