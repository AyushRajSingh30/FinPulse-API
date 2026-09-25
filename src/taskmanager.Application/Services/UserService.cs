using AutoMapper;
using Microsoft.Extensions.Configuration;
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
using System.Diagnostics;

namespace taskmanager.Application.Services
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IUserOtpRepository _userOtpRepository;
        private readonly IUserInvitedRepository _userInvitedRepository;
        private readonly IEmailService _emailService;
        private readonly ITimelineService _timelineService;
        private readonly IEncryption _encryption;
        private readonly ILogger _logger;
        private readonly IJwtUtils _jwtUtils;
        private readonly IConfiguration _configuration;
        private readonly IMapper _mapper;
        private readonly ICompanyRepository? _companyRepository;

        public UserService(
            IUserRepository userRepository,
            IUserOtpRepository userOtpRepository,
            IUserInvitedRepository userInvitedRepository,
            IEmailService emailService,
            ITimelineService timelineService,
            IEncryption encryption,
            IJwtUtils jwtUtils,
            IConfiguration configuration,
            IMapper mapper,
            ILoggerProvider logger,
            ICompanyRepository? companyRepository = null)
        {
            _userRepository = userRepository;
            _userOtpRepository = userOtpRepository;
            _userInvitedRepository = userInvitedRepository;
            _emailService = emailService;
            _timelineService = timelineService;
            _encryption = encryption;
            _jwtUtils = jwtUtils;
            _configuration = configuration;
            _mapper = mapper;
            _logger = logger.GetLogger<UserService>();
            _companyRepository = companyRepository;
        }

        /// <summary>
        /// Asynchronously creates a new user, saving it to the database.
        /// </summary>
        public async Task<Users> CreateUserAsync(LoggingProperties loggingProperties, Users user, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(CreateUserAsync), watch.ElapsedMilliseconds);

                await _userRepository.CreateAsync(loggingProperties, user, cancellationToken);
                return user;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(CreateUserAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(CreateUserAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task InviteUserAsync(LoggingProperties loggingProperties, InviteUserDto dto, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(InviteUserAsync), watch.ElapsedMilliseconds);

                if (!string.IsNullOrEmpty(dto.Email))
                {
                    dto.Email = dto.Email.Trim().ToLowerInvariant();
                }

                var user = await _userRepository.GetByEmailAsync(loggingProperties, dto.Email, cancellationToken);

                if (user != null && user.Status == UserStatus.Active)
                {
                    throw AppException.Conflict("User already exists and is active.");
                }

                if (user == null)
                {
                    user = _mapper.Map<Users>(dto);
                    user.Status = UserStatus.IsPending;
                    user.CreatedOn = DateTime.UtcNow;
                    user.ModifiedOn = DateTime.UtcNow;
                    user.CreatedBy = loggingProperties.UserID;
                    user.ModifiedBy = loggingProperties.UserID;

                    await _userRepository.CreateAsync(loggingProperties, user, cancellationToken);
                }

                var token = _jwtUtils.GenerateInviteToken(dto.Email);

                double.TryParse(_configuration[Constants.Jwt.InviteTokenTtl], out var inviteTtlMinutes);
                if (inviteTtlMinutes <= 0) inviteTtlMinutes = 1440;
                var expiresAt = DateTime.UtcNow.AddMinutes(inviteTtlMinutes);

                var existingInvite = await _userInvitedRepository.GetByEmailAsync(loggingProperties, dto.Email, cancellationToken);
                if (existingInvite != null)
                {
                    existingInvite.Token = token;
                    existingInvite.ExpiresAt = expiresAt;
                    existingInvite.ModifiedOn = DateTime.UtcNow;
                    existingInvite.ModifiedBy = loggingProperties.UserID;
                    await _userInvitedRepository.UpdateAsync(loggingProperties, existingInvite, cancellationToken);
                }
                else
                {
                    var userInvited = new UserInvited
                    {
                        UserId = user.Id,
                        Email = dto.Email,
                        Token = token,
                        ExpiresAt = expiresAt,
                        CreatedOn = DateTime.UtcNow,
                        ModifiedOn = DateTime.UtcNow,
                        CreatedBy = loggingProperties.UserID,
                        ModifiedBy = loggingProperties.UserID
                    };
                    await _userInvitedRepository.CreateAsync(loggingProperties, userInvited, cancellationToken);
                }

                var acceptInviteUrlFormat = _configuration[Constants.Frontend.AcceptInviteUrl];
                var inviteLink = string.Format(acceptInviteUrlFormat, token);
                await _emailService.SendInviteEmailAsync(loggingProperties, dto.Email, inviteLink, cancellationToken);

                try
                {
                    await _timelineService.RecordActivityAsync(loggingProperties, new CreateTimelineEventDto
                    {
                        EntityType = EntityType.User,
                        EntityId = user.Id,
                        EntityName = $"{user.FName} {user.LName}".Trim(),
                        Action = TimelineAction.Invited,
                        Title = "User Invited",
                        Description = $"Invited user '{dto.Email}'",
                        PerformedByUserId = loggingProperties.UserID,
                        CompanyId = user.CompanyId ?? loggingProperties.CompanyId
                    }, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.Enrich(loggingProperties).Warning("Failed to record timeline activity for InviteUserAsync: {Message}", ex.Message);
                }
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(InviteUserAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(InviteUserAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Asynchronously retrieves a user by their ID.
        /// </summary>
        public async Task<Users?> GetUserByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetUserByIdAsync), watch.ElapsedMilliseconds);

                return await _userRepository.GetByIdAsync(loggingProperties, id, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(GetUserByIdAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(GetUserByIdAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Asynchronously retrieves detailed user information by unique identifier.
        /// </summary>
        public async Task<UserDetailDto?> GetUserDetailedByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetUserDetailedByIdAsync), watch.ElapsedMilliseconds);

                return await _userRepository.GetUserDetailedByIdAsync(loggingProperties, id, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(GetUserDetailedByIdAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(GetUserDetailedByIdAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Asynchronously retrieves a user by their email address.
        /// </summary>
        public async Task<Users?> GetByEmailAsync(LoggingProperties loggingProperties, string email, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetByEmailAsync), watch.ElapsedMilliseconds);

                var normalizedEmail = email?.Trim().ToLowerInvariant() ?? string.Empty;
                return await _userRepository.GetByEmailAsync(loggingProperties, normalizedEmail, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(GetByEmailAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(GetByEmailAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<ListResponseDto> GetUsersAsync(LoggingProperties loggingProperties, UserFilterDto filter, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetUsersAsync), watch.ElapsedMilliseconds);

                var (users, totalCount) = await _userRepository.GetUsersAsync(loggingProperties, filter, cancellationToken);

                int totalPages = filter.PageSize > 0
                    ? (int)Math.Ceiling((double)totalCount / filter.PageSize)
                    : 0;

                return new ListResponseDto
                {
                    Items = users,
                    TotalCount = totalCount,
                    TotalPages = totalPages
                };
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(GetUsersAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(GetUsersAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Asynchronously updates an existing user's information, checking for email conflicts, and returns the detailed user DTO.
        /// </summary>
        public async Task<UserDetailDto?> UpdateUserAsync(LoggingProperties loggingProperties, string id, UserUpdateDto dto, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(UpdateUserAsync), watch.ElapsedMilliseconds);

                // Step 1: Find the existing user
                var user = await _userRepository.GetByIdAsync(loggingProperties, id, cancellationToken);
                if (user == null)
                {
                    throw AppException.NotFound(string.Format(AppMessage.UserNotFoundFormat, id));
                }

                // Step 2: Check for email conflicts if changing the email
                if (!string.IsNullOrWhiteSpace(dto.Email) && !string.Equals(user.Email, dto.Email, StringComparison.OrdinalIgnoreCase))
                {
                    var userWithEmail = await _userRepository.GetByEmailAsync(loggingProperties, dto.Email, cancellationToken);
                    if (userWithEmail != null)
                    {
                        throw AppException.Conflict(string.Format(AppMessage.UserEmailConflictFormat, dto.Email));
                    }
                    user.Email = dto.Email.Trim().ToLowerInvariant();
                }

                // Step 3: Map values
                _mapper.Map(dto, user);
                user.ModifiedOn = DateTime.UtcNow;

                await _userRepository.UpdateAsync(loggingProperties, user, cancellationToken);

                try
                {
                    await _timelineService.RecordActivityAsync(loggingProperties, new CreateTimelineEventDto
                    {
                        EntityType = EntityType.User,
                        EntityId = user.Id,
                        EntityName = $"{user.FName} {user.LName}".Trim(),
                        Action = TimelineAction.Updated,
                        Title = "User Updated",
                        Description = $"Updated profile of user '{user.Email}'",
                        PerformedByUserId = loggingProperties.UserID,
                        CompanyId = user.CompanyId ?? loggingProperties.CompanyId
                    }, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.Enrich(loggingProperties).Warning("Failed to record timeline activity for UpdateUserAsync: {Message}", ex.Message);
                }

                var userDetails = await _userRepository.GetUserDetailedByIdAsync(loggingProperties, user.Id, cancellationToken);
                if (userDetails == null)
                {
                    userDetails = new UserDetailDto
                    {
                        Id = user.Id,
                        FName = user.FName,
                        LName = user.LName,
                        Email = user.Email,
                        Role = user.Role,
                        Status = user.Status,
                        Designation = user.Designation,
                        ProfilePicture = user.ProfilePicture,
                        PhoneCode = user.PhoneCode,
                        PhoneNumber = user.PhoneNumber,
                        TwoFactorEnabled = user.TwoFactorEnabled,
                        AuthProvider = user.AuthProvider,
                    };
                }

                return userDetails;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(UpdateUserAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(UpdateUserAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task AcceptInviteAsync(LoggingProperties loggingProperties, AcceptInviteDto dto, string ipAddress, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(AcceptInviteAsync), watch.ElapsedMilliseconds);

                var authUser = _jwtUtils.ValidateInviteToken(dto.Token);
                if (authUser == null || string.IsNullOrEmpty(authUser.UserId))
                {
                    throw AppException.Unauthorized(AppMessage.InvalidOrExpiredInviteToken);
                }

                var email = authUser.UserId; // ClaimsTypes.Email was mapped to UserId in ValidateInviteToken

                var userInvited = await _userInvitedRepository.GetByEmailAsync(loggingProperties, email, cancellationToken);
                if (userInvited == null || userInvited.Token != dto.Token)
                {
                    throw AppException.Unauthorized(AppMessage.InvalidInviteToken);
                }

                if (userInvited.ExpiresAt < DateTime.UtcNow)
                {
                    throw AppException.Unauthorized(AppMessage.InviteTokenExpired);
                }

                var user = await _userRepository.GetByEmailAsync(loggingProperties, email, cancellationToken);
                if (user == null)
                {
                    throw AppException.NotFound(string.Format(AppMessage.UserNotFoundFormat, email));
                }

                user.Password = _encryption.EncryptString(dto.Password);
                user.Status = UserStatus.Active;
                user.ModifiedOn = DateTime.UtcNow;
                user.AuthProvider = AuthProvider.Local;

                await _userRepository.UpdateAsync(loggingProperties, user, cancellationToken);
                await _userInvitedRepository.DeleteAsync(loggingProperties, userInvited.Id, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(AcceptInviteAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(AcceptInviteAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Asynchronously verifies a user's email address using an OTP.
        /// </summary>
        public async Task VerifyEmailAsync(LoggingProperties loggingProperties, VerifyOtpRequestDto request, string ipAddress, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(VerifyEmailAsync), watch.ElapsedMilliseconds);

                // Step 1: Retrieve user by email
                var user = await _userRepository.GetByEmailAsync(loggingProperties, request.Email, cancellationToken);
                if (user == null)
                {
                    throw AppException.NotFound(string.Format(AppMessage.UserNotFoundFormat, request.Email));
                }

                // If user is already active, throw a Conflict/BadRequest
                if (user.Status == UserStatus.Active)
                {
                    throw AppException.Conflict("User email is already verified and active.");
                }

                // Step 2: Retrieve active OTP for user
                var userOtp = await _userOtpRepository.GetActiveOtpByUserIdAsync(loggingProperties, user.Id, cancellationToken);
                if (userOtp == null)
                {
                    throw AppException.Unauthorized(AppMessage.InvalidOtp);
                }

                // Step 3: Validate OTP code
                if (userOtp.OtpCode != request.OtpCode)
                {
                    userOtp.Attempts++;
                    if (userOtp.Attempts >= 3)
                    {
                        await _userOtpRepository.DeleteAsync(loggingProperties, userOtp.Id, cancellationToken);
                        throw AppException.Unauthorized(AppMessage.OtpAttemptsExceeded);
                    }
                    await _userOtpRepository.UpdateAsync(loggingProperties, userOtp, cancellationToken);
                    throw AppException.Unauthorized(AppMessage.InvalidOtp);
                }

                // Step 4: OTP matches, delete OTP and activate user
                await _userOtpRepository.DeleteAsync(loggingProperties, userOtp.Id, cancellationToken);

                user.Status = UserStatus.Active;
                user.ModifiedOn = DateTime.UtcNow;
                await _userRepository.UpdateAsync(loggingProperties, user, cancellationToken);

                try
                {
                    await _timelineService.RecordActivityAsync(loggingProperties, new CreateTimelineEventDto
                    {
                        EntityType = EntityType.User,
                        EntityId = user.Id,
                        EntityName = $"{user.FName} {user.LName}".Trim(),
                        Action = TimelineAction.Verified,
                        Title = "User Verified",
                        Description = $"User '{user.Email}' verified email via OTP",
                        PerformedByUserId = user.Id,
                        CompanyId = user.CompanyId
                    }, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.Enrich(loggingProperties).Warning("Failed to record timeline activity for VerifyEmailAsync: {Message}", ex.Message);
                }
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(VerifyEmailAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(VerifyEmailAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Asynchronously deletes a user by their ID.
        /// </summary>
        public async Task<bool> DeleteUserAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(DeleteUserAsync), watch.ElapsedMilliseconds);

                var existingUser = await _userRepository.GetByIdAsync(loggingProperties, id, cancellationToken);
                var userName = existingUser != null ? $"{existingUser.FName} {existingUser.LName}".Trim() : id;
                var userEmail = existingUser?.Email ?? id;
                var companyId = existingUser?.CompanyId;

                var deleted = await _userRepository.DeleteAsync(loggingProperties, id, cancellationToken);
                if (!deleted)
                {
                    throw AppException.NotFound(string.Format(AppMessage.UserNotFoundFormat, id));
                }

                try
                {
                    await _timelineService.RecordActivityAsync(loggingProperties, new CreateTimelineEventDto
                    {
                        EntityType = EntityType.User,
                        EntityId = id,
                        EntityName = userName,
                        Action = TimelineAction.Deleted,
                        Title = "User Deleted",
                        Description = $"Deleted user '{userEmail}'",
                        PerformedByUserId = loggingProperties.UserID,
                        CompanyId = companyId ?? loggingProperties.CompanyId
                    }, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.Enrich(loggingProperties).Warning("Failed to record timeline activity for DeleteUserAsync: {Message}", ex.Message);
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(DeleteUserAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(DeleteUserAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<UserCompanyDetailsDto?> GetUserCompanyDetailsAsync(
            LoggingProperties loggingProperties,
            UserCompanyFilterDto filter,
            CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
               
                var result = await _userRepository.GetUserCompanyDetailsAsync(loggingProperties, filter, cancellationToken);
                if (result == null || (result.Company == null && result.PrimaryContact == null))
                {
                    throw AppException.NotFound(string.Format(AppMessage.CompanyNotFoundFormat, filter.CompanyId ?? filter.UserId));
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(GetUserCompanyDetailsAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(GetUserCompanyDetailsAsync), watch.ElapsedMilliseconds);
            }
        }
    }
}
