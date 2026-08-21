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
using taskmanager.Domain.Enums;
using taskmanager.Domain.Exceptions;

namespace taskmanager.Application.Services
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

    public class TimelineService : ITimelineService
    {
        private readonly ITimelineRepository _timelineRepository;
        private readonly IUserRepository _userRepository;
        private readonly IMapper _mapper;
        private readonly ILogger _logger;

        public TimelineService(
            ITimelineRepository timelineRepository,
            IUserRepository userRepository,
            IMapper mapper,
            ILoggerProvider loggerProvider)
        {
            _timelineRepository = timelineRepository;
            _userRepository = userRepository;
            _mapper = mapper;
            _logger = loggerProvider.GetLogger<TimelineService>();
        }

        public async Task<TimelineResponseDto> RecordActivityAsync(LoggingProperties loggingProperties, CreateTimelineEventDto dto, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(RecordActivityAsync), watch.ElapsedMilliseconds);

                var timelineEvent = _mapper.Map<TimelineEvent>(dto);
                timelineEvent.CreatedBy = string.IsNullOrWhiteSpace(dto.PerformedByUserId) ? loggingProperties.UserID : dto.PerformedByUserId;
                timelineEvent.CompanyId = string.IsNullOrWhiteSpace(dto.CompanyId) ? loggingProperties.CompanyId : dto.CompanyId;
                timelineEvent.CreatedOn = DateTime.UtcNow;
                timelineEvent.ModifiedOn = DateTime.UtcNow;

                if (string.IsNullOrWhiteSpace(timelineEvent.PerformedByName) && !string.IsNullOrWhiteSpace(timelineEvent.CreatedBy))
                {
                    var user = await _userRepository.GetByIdAsync(loggingProperties, timelineEvent.CreatedBy, cancellationToken);
                    if (user != null)
                    {
                        timelineEvent.PerformedByName = $"{user.FName} {user.LName}".Trim();
                        timelineEvent.PerformedByEmail = user.Email;
                    }
                }

                var createdEvent = await _timelineRepository.CreateAsync(loggingProperties, timelineEvent, cancellationToken);
                return _mapper.Map<TimelineResponseDto>(createdEvent);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(RecordActivityAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(RecordActivityAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<TimelineListDto> GetTimelineAsync(LoggingProperties loggingProperties, TimelineFilterDto filter, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetTimelineAsync), watch.ElapsedMilliseconds);

                var (items, totalCount) = await _timelineRepository.GetTimelineAsync(loggingProperties, filter, cancellationToken);

                var pageSize = filter.PageSize <= 0 ? 50 : filter.PageSize;
                var pageIndex = filter.PageIndex <= 0 ? 1 : filter.PageIndex;
                var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

                var mappedItems = _mapper.Map<List<TimelineResponseDto>>(items);

                return new TimelineListDto
                {
                    Items = mappedItems,
                    TotalCount = totalCount,
                    TotalPages = totalPages,
                    PageIndex = pageIndex,
                    PageSize = pageSize
                };
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetTimelineAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetTimelineAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<TimelineResponseDto?> GetByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetByIdAsync), watch.ElapsedMilliseconds);

                var timelineEvent = await _timelineRepository.GetByIdAsync(loggingProperties, id, cancellationToken);
                if (timelineEvent == null)
                {
                    throw AppException.NotFound(string.Format(AppMessage.TimelineEventNotFoundFormat, id));
                }

                return _mapper.Map<TimelineResponseDto>(timelineEvent);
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

        public async Task<bool> DeleteTimelineEventAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(DeleteTimelineEventAsync), watch.ElapsedMilliseconds);

                var existingEvent = await _timelineRepository.GetByIdAsync(loggingProperties, id, cancellationToken);
                if (existingEvent == null)
                {
                    throw AppException.NotFound(string.Format(AppMessage.TimelineEventNotFoundFormat, id));
                }

                return await _timelineRepository.DeleteAsync(loggingProperties, id, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(DeleteTimelineEventAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(DeleteTimelineEventAsync), watch.ElapsedMilliseconds);
            }
        }
    }
}
