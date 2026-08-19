using System.Diagnostics;
using AutoMapper;
using leadtracker.Application.DTOs.Common;
using leadtracker.Application.DTOs.RequestDto;
using leadtracker.Application.DTOs.ResponseDto;
using leadtracker.Application.Interfaces.Repositories;
using leadtracker.Application.Interfaces.Services;
using leadtracker.Application.Logging;
using leadtracker.Domain.Entities;
using leadtracker.Domain.Enums;
using leadtracker.Domain.Exceptions;

namespace leadtracker.Application.Services
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = leadtracker.Application.Interfaces.Services.ILoggerProvider;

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

                // Populate PerformedBy details if not explicitly specified
                var actorUserId = !string.IsNullOrWhiteSpace(dto.PerformedByUserId) ? dto.PerformedByUserId : loggingProperties.UserID;
                timelineEvent.CreatedBy = actorUserId;
                timelineEvent.CompanyId = !string.IsNullOrWhiteSpace(dto.CompanyId) ? dto.CompanyId : loggingProperties.CompanyId;

                if (!string.IsNullOrWhiteSpace(actorUserId) && (string.IsNullOrWhiteSpace(timelineEvent.PerformedByName) || string.IsNullOrWhiteSpace(timelineEvent.PerformedByEmail)))
                {
                    try
                    {
                        var actorUser = await _userRepository.GetByIdAsync(loggingProperties, actorUserId, cancellationToken);
                        if (actorUser != null)
                        {
                            if (string.IsNullOrWhiteSpace(timelineEvent.PerformedByName))
                            {
                                timelineEvent.PerformedByName = $"{actorUser.FName} {actorUser.LName}".Trim();
                            }
                            if (string.IsNullOrWhiteSpace(timelineEvent.PerformedByEmail))
                            {
                                timelineEvent.PerformedByEmail = actorUser.Email;
                            }
                        }
                    }
                    catch
                    {
                        // Fallback if user lookup fails
                    }
                }

                if (string.IsNullOrWhiteSpace(timelineEvent.PerformedByName))
                {
                    timelineEvent.PerformedByName = "System / User";
                }

                timelineEvent.CreatedOn = DateTime.UtcNow;
                timelineEvent.ModifiedOn = DateTime.UtcNow;
                timelineEvent.CreatedBy = actorUserId;
                timelineEvent.ModifiedBy = actorUserId;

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
                    throw AppException.NotFound($"Timeline event with ID '{id}' was not found.");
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

        public async Task<TimelineListDto> GetTimelineByEntityAsync(LoggingProperties loggingProperties, EntityType entityType, string entityId, int pageIndex = 1, int pageSize = 50, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetTimelineByEntityAsync), watch.ElapsedMilliseconds);

                var filter = new TimelineFilterDto
                {
                    EntityType = entityType,
                    EntityId = entityId,
                    PageIndex = pageIndex,
                    PageSize = pageSize
                };

                return await GetTimelineAsync(loggingProperties, filter, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetTimelineByEntityAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetTimelineByEntityAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<TimelineListDto> GetTimelineByUserAsync(LoggingProperties loggingProperties, string userId, int pageIndex = 1, int pageSize = 50, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetTimelineByUserAsync), watch.ElapsedMilliseconds);

                var filter = new TimelineFilterDto
                {
                    PerformedByUserId = userId,
                    PageIndex = pageIndex,
                    PageSize = pageSize
                };

                return await GetTimelineAsync(loggingProperties, filter, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetTimelineByUserAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetTimelineByUserAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<bool> DeleteTimelineEventAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(DeleteTimelineEventAsync), watch.ElapsedMilliseconds);

                var deleted = await _timelineRepository.DeleteAsync(loggingProperties, id, cancellationToken);
                if (!deleted)
                {
                    throw AppException.NotFound($"Timeline event with ID '{id}' was not found.");
                }

                return true;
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
