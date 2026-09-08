using System.Diagnostics;
using AutoMapper;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using taskmanager.Domain.Entities;
using taskmanager.Domain.Exceptions;

namespace taskmanager.Application.Services
{
    using ILogger = Serilog.ILogger;

    public class LabelService : ILabelService
    {
        private readonly ILabelRepository _labelRepository;
        private readonly ITaskService _taskService;
        private readonly IMapper _mapper;
        private readonly ILogger _logger;

        public LabelService(ILabelRepository labelRepository, ITaskService taskService, IMapper mapper, ILoggerProvider loggerProvider)
        {
            _labelRepository = labelRepository;
            _taskService = taskService;
            _mapper = mapper;
            _logger = loggerProvider.GetLogger<LabelService>();
        }

        public async Task<LabelResponseDto> CreateLabelAsync(LoggingProperties loggingProperties, CreateLabelDto dto, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(CreateLabelAsync), watch.ElapsedMilliseconds);

                if (string.IsNullOrWhiteSpace(dto.Name))
                {
                    throw AppException.BadRequest(AppMessage.LabelNameRequired);
                }

                var cleanName = dto.Name.Trim();
                var existing = await _labelRepository.GetByNameAsync(loggingProperties, cleanName, cancellationToken);
                if (existing != null)
                {
                    throw AppException.Conflict(string.Format(AppMessage.LabelAlreadyExistsFormat, cleanName));
                }

                var label = _mapper.Map<LabelItem>(dto);
                label.Name = cleanName;
                label.CompanyId = loggingProperties.CompanyId;
                label.CreatedBy = loggingProperties.UserID;
                label.ModifiedBy = loggingProperties.UserID;
                label.CreatedOn = DateTime.UtcNow;
                label.ModifiedOn = DateTime.UtcNow;

                var createdLabel = await _labelRepository.CreateAsync(loggingProperties, label, cancellationToken);
                return _mapper.Map<LabelResponseDto>(createdLabel);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(CreateLabelAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(CreateLabelAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<LabelResponseDto?> GetLabelByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetLabelByIdAsync), watch.ElapsedMilliseconds);

                var label = await _labelRepository.GetByIdAsync(loggingProperties, id, cancellationToken);
                if (label == null)
                {
                    throw AppException.NotFound(string.Format(AppMessage.LabelNotFoundFormat, id));
                }

                return _mapper.Map<LabelResponseDto>(label);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetLabelByIdAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetLabelByIdAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<ListResponseDto> GetLabelsAsync(LoggingProperties loggingProperties, LabelFilterDto filter, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetLabelsAsync), watch.ElapsedMilliseconds);

                var (items, totalCount) = await _labelRepository.GetLabelsAsync(loggingProperties, filter, cancellationToken);

                int totalPages = filter.PageSize > 0
                    ? (int)Math.Ceiling((double)totalCount / filter.PageSize)
                    : 0;

                return new ListResponseDto
                {
                    Items = items,
                    TotalCount = totalCount,
                    TotalPages = totalPages
                };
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

        public async Task<LabelResponseDto> UpdateLabelAsync(LoggingProperties loggingProperties, string id, UpdateLabelDto dto, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(UpdateLabelAsync), watch.ElapsedMilliseconds);

                var label = await _labelRepository.GetByIdAsync(loggingProperties, id, cancellationToken);
                if (label == null)
                {
                    throw AppException.NotFound(string.Format(AppMessage.LabelNotFoundFormat, id));
                }

                if (!string.IsNullOrWhiteSpace(dto.Name))
                {
                    var cleanName = dto.Name.Trim();
                    if (!cleanName.Equals(label.Name, StringComparison.OrdinalIgnoreCase))
                    {
                        var existing = await _labelRepository.GetByNameAsync(loggingProperties, cleanName, cancellationToken);
                        if (existing != null && existing.Id != id)
                        {
                            throw AppException.Conflict(string.Format(AppMessage.LabelAlreadyExistsFormat, cleanName));
                        }
                    }
                    label.Name = cleanName;
                }

                if (!string.IsNullOrWhiteSpace(dto.Color))
                {
                    label.Color = dto.Color;
                }

                if (dto.IsPinned.HasValue)
                {
                    label.IsPinned = dto.IsPinned.Value;
                }

                if (dto.IsArchived.HasValue)
                {
                    label.IsArchived = dto.IsArchived.Value;
                    if (label.IsArchived)
                    {
                        try
                        {
                            await _taskService.RemoveLabelFromTasksAsync(loggingProperties, id, cancellationToken);
                        }
                        catch (Exception ex)
                        {
                            _logger.Enrich(loggingProperties).Warning("Failed to unlink archived label {LabelId} from tasks: {Message}", id, ex.Message);
                        }
                    }
                }

                label.ModifiedBy = loggingProperties.UserID;
                label.ModifiedOn = DateTime.UtcNow;

                var updatedLabel = await _labelRepository.UpdateAsync(loggingProperties, label, cancellationToken);
                return _mapper.Map<LabelResponseDto>(updatedLabel);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(UpdateLabelAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(UpdateLabelAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<LabelResponseDto> TogglePinAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(TogglePinAsync), watch.ElapsedMilliseconds);

                var label = await _labelRepository.GetByIdAsync(loggingProperties, id, cancellationToken);
                if (label == null)
                {
                    throw AppException.NotFound(string.Format(AppMessage.LabelNotFoundFormat, id));
                }

                label.IsPinned = !label.IsPinned;
                label.ModifiedBy = loggingProperties.UserID;
                label.ModifiedOn = DateTime.UtcNow;

                var updatedLabel = await _labelRepository.UpdateAsync(loggingProperties, label, cancellationToken);
                return _mapper.Map<LabelResponseDto>(updatedLabel);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(TogglePinAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(TogglePinAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task DeleteLabelAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(DeleteLabelAsync), watch.ElapsedMilliseconds);

                var label = await _labelRepository.GetByIdAsync(loggingProperties, id, cancellationToken);
                if (label == null)
                {
                    throw AppException.NotFound(string.Format(AppMessage.LabelNotFoundFormat, id));
                }

                await _labelRepository.DeleteAsync(loggingProperties, id, cancellationToken);

                try
                {
                    await _taskService.RemoveLabelFromTasksAsync(loggingProperties, id, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.Enrich(loggingProperties).Warning("Failed to unlink deleted label {LabelId} from tasks: {Message}", id, ex.Message);
                }
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(DeleteLabelAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(DeleteLabelAsync), watch.ElapsedMilliseconds);
            }
        }
    }
}
