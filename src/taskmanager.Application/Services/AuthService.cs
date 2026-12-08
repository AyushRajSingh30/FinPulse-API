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

    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly ICompanyRepository _companyRepository;
        private readonly IRefreshTokenRepository _refreshTokenRepository;
        private readonly IUserOtpRepository _userOtpRepository;
        private readonly IUserService _userService;
        private readonly IEncryption _encryption;
        private readonly IEmailService _emailService;
        private readonly IJwtUtils _jwtUtils;
        private readonly IReferenceTokenService _referenceTokenService;
        private readonly ILogger _logger;
        private readonly IConfiguration _configuration;
        private readonly IEnumerable<ISocialTokenValidator> _socialTokenValidators;
        private readonly IMapper _mapper;
        private readonly IRolePermissionService _rolePermissionService;

        public AuthService(
            IUserRepository userRepository,
            ICompanyRepository companyRepository,
            IRefreshTokenRepository refreshTokenRepository,
            IUserOtpRepository userOtpRepository,
            IUserService userService,
            IEmailService emailService,
            IEncryption encryption,
            IJwtUtils jwtUtils,
            IReferenceTokenService referenceTokenService,
            ILoggerProvider logger,
            IConfiguration configuration,
            IEnumerable<ISocialTokenValidator> socialTokenValidators,
            IMapper mapper,
            IRolePermissionService rolePermissionService)
        {
            _userRepository = userRepository;
            _companyRepository = companyRepository;
            _refreshTokenRepository = refreshTokenRepository;
            _userOtpRepository = userOtpRepository;
            _userService = userService;
            _emailService = emailService;
            _encryption = encryption;
            _jwtUtils = jwtUtils;
            _referenceTokenService = referenceTokenService;
            _logger = logger.GetLogger<AuthService>();
            _configuration = configuration;
            _socialTokenValidators = socialTokenValidators;
            _mapper = mapper;
            _rolePermissionService = rolePermissionService;
        }

        /// <summary>
        /// Registers a new user.
        /// </summary>
        public async Task<UserResponseDto> RegisterAsync(LoggingProperties loggingProperties, UserCreateDto dto, string ipAddress, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(RegisterAsync), watch.ElapsedMilliseconds);

                if (!string.IsNullOrEmpty(dto.Email))
                {
                    dto.Email = dto.Email.Trim().ToLowerInvariant();
                }

                // Step 1: Check if the user email already exists
                var existingUser = await _userService.GetByEmailAsync(loggingProperties, dto.Email, cancellationToken);
                if (existingUser != null)
                {
                    throw AppException.Conflict(string.Format(AppMessage.UserEmailConflictFormat, dto.Email));
                }

                // Step 2: Encrypt password
                var encryptedPassword = _encryption.EncryptString(dto.Password);

                // Step 3: Map model
                var user = _mapper.Map<Users>(dto);
                user.Password = encryptedPassword;
                user.Status = UserStatus.IsPending;
                user.PasswordUpdateOn = DateTime.UtcNow;
                user.CreatedOn = DateTime.UtcNow;
                user.ModifiedOn = DateTime.UtcNow;
                user.AuthProvider = AuthProvider.Local;
                user.LinkedProviders = new List<string> { AuthProvider.Local.ToString() };
                user.Role = UserRole.IndividualUser;

                var externalUser = _configuration[Constants.SystemUsers.ExternalUser] ?? Guid.Empty.ToString();
                user.CreatedBy = externalUser;
                user.ModifiedBy = externalUser;

                await _userService.CreateUserAsync(loggingProperties, user, cancellationToken);

                // Generate OTP for email verification
                await GenerateSaveAndSendOtpAsync(loggingProperties, user, ipAddress, cancellationToken);

                return _mapper.Map<UserResponseDto>(user);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(RegisterAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(RegisterAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Verifies a user's email verification OTP.
        /// </summary>
        public async Task<LoginResponseDto> VerifyEmailAsync(LoggingProperties loggingProperties, VerifyOtpRequestDto request, string ipAddress, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(VerifyEmailAsync), watch.ElapsedMilliseconds);

                if (!string.IsNullOrEmpty(request.Email))
                {
                    request.Email = request.Email.Trim().ToLowerInvariant();
                }

                await _userService.VerifyEmailAsync(loggingProperties, request, ipAddress, cancellationToken);

                var user = await _userRepository.GetByEmailAsync(loggingProperties, request.Email, cancellationToken);
                if (user == null)
                {
                    throw AppException.Unauthorized(AppMessage.UserNotFound);
                }

                if (user.Role == UserRole.Admin && !string.IsNullOrEmpty(user.CompanyId))
                {
                    var company = await _companyRepository.GetByIdAsync(loggingProperties, user.CompanyId, cancellationToken);
                    if (company != null && company.Status != CompanyStatus.IsActive)
                    {
                        company.Status = CompanyStatus.IsActive;
                        company.ModifiedOn = DateTime.UtcNow;
                        await _companyRepository.UpdateAsync(loggingProperties, company, cancellationToken);
                    }
                }

                return await GenerateAuthResponseAsync(loggingProperties, user, ipAddress, cancellationToken);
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
        /// Validates client email/password, tracks attempts to lock accounts at 5 failures, and dispatches 2FA OTP if enabled.
        /// </summary>
        public async Task<LoginResponseDto> LoginAsync(LoggingProperties loggingProperties, LoginRequestDto request, string ipAddress, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(LoginAsync), watch.ElapsedMilliseconds);

                if (!string.IsNullOrEmpty(request.Email))
                {
                    request.Email = request.Email.Trim().ToLowerInvariant();
                }

                var user = await _userRepository.GetByEmailAsync(loggingProperties, request.Email, cancellationToken);
                if (user == null)
                {
                    throw AppException.Unauthorized(AppMessage.InvalidCredentials);
                }

                // Check user status
                if (user.Status == UserStatus.IsPending)
                {
                    throw AppException.Unauthorized(AppMessage.EmailNotVerified);
                }
                if (user.Status == UserStatus.InActive)
                {
                    throw AppException.Unauthorized(AppMessage.UserNotActive);
                }

                // Check lockout status
                if (user.IsLocked)
                {
                    throw AppException.Unauthorized(AppMessage.AccountLocked);
                }

                var encryptedPassword = _encryption.EncryptString(request.Password);
                if (user.Password != encryptedPassword)
                {
                    user.NumberOfAttempts = (user.NumberOfAttempts ?? 0) + 1;
                    if (user.NumberOfAttempts >= 5)
                    {
                        user.IsLocked = true;
                        await _userRepository.UpdateAsync(loggingProperties, user, cancellationToken);
                        throw AppException.Unauthorized(AppMessage.AccountLocked);
                    }
                    await _userRepository.UpdateAsync(loggingProperties, user, cancellationToken);
                    throw AppException.Unauthorized(AppMessage.InvalidCredentials);
                }

                // Successful verification: Reset number of attempts
                user.NumberOfAttempts = 0;
                user.LastLogin = DateTime.UtcNow;
                await _userRepository.UpdateAsync(loggingProperties, user, cancellationToken);

                // Check if 2-Factor Authentication is enabled
                if (user.TwoFactorEnabled)
                {
                    // Clean up previous active OTPs for this user
                    await _userOtpRepository.DeleteByUserIdAsync(loggingProperties, user.Id, cancellationToken);

                    await GenerateSaveAndSendOtpAsync(loggingProperties, user, ipAddress, cancellationToken);

                    return new LoginResponseDto
                    {
                        IsTwoFactorRequired = true
                    };
                }

                // Direct login - Generate JWT and Refresh token
                return await GenerateAuthResponseAsync(loggingProperties, user, ipAddress, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(LoginAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(LoginAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Validates OTP code, clears OTP state on user record, and grants authentication tokens.
        /// </summary>
        public async Task<LoginResponseDto> VerifyOtpAsync(LoggingProperties loggingProperties, VerifyOtpRequestDto request, string ipAddress, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(VerifyOtpAsync), watch.ElapsedMilliseconds);

                if (!string.IsNullOrEmpty(request.Email))
                {
                    request.Email = request.Email.Trim().ToLowerInvariant();
                }

                var user = await _userRepository.GetByEmailAsync(loggingProperties, request.Email, cancellationToken);
                if (user == null)
                {
                    throw AppException.Unauthorized(AppMessage.UserNotFound);
                }

                if (user.IsLocked)
                {
                    throw AppException.Unauthorized(AppMessage.AccountLocked);
                }
                if (user.Status == UserStatus.IsPending)
                {
                    throw AppException.Unauthorized(AppMessage.EmailNotVerified);
                }
                if (user.Status == UserStatus.InActive)
                {
                    throw AppException.Unauthorized(AppMessage.UserNotActive);
                }

                // Load OTP record from separate collection
                var userOtp = await _userOtpRepository.GetActiveOtpByUserIdAsync(loggingProperties, user.Id, cancellationToken);
                if (userOtp == null)
                {
                    throw AppException.Unauthorized(AppMessage.InvalidOtp);
                }

                // Verify client IP matches original login request origin
                if (userOtp.IpAddress != ipAddress)
                {
                    throw AppException.Unauthorized(AppMessage.InvalidRequestOrigin);
                }

                // Verify OTP is correct
                if (userOtp.OtpCode != request.OtpCode)
                {
                    userOtp.Attempts++;
                    if (userOtp.Attempts >= 3)
                    {
                        // Revoke OTP record immediately
                        await _userOtpRepository.DeleteAsync(loggingProperties, userOtp.Id, cancellationToken);
                        throw AppException.Unauthorized(AppMessage.OtpAttemptsExceeded);
                    }
                    await _userOtpRepository.UpdateAsync(loggingProperties, userOtp, cancellationToken);
                    throw AppException.Unauthorized(AppMessage.InvalidOtp);
                }

                // Successful verification: delete OTP record
                await _userOtpRepository.DeleteAsync(loggingProperties, userOtp.Id, cancellationToken);

                // Reset user attempts
                user.NumberOfAttempts = 0;
                await _userRepository.UpdateAsync(loggingProperties, user, cancellationToken);

                // Generate Auth tokens
                return await GenerateAuthResponseAsync(loggingProperties, user, ipAddress, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(VerifyOtpAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(VerifyOtpAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Resends a 2-factor or verification OTP.
        /// </summary>
        public async Task ResendOtpAsync(LoggingProperties loggingProperties, ResendOtpRequestDto request, string ipAddress, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(ResendOtpAsync), watch.ElapsedMilliseconds);

                if (!string.IsNullOrEmpty(request.Email))
                {
                    request.Email = request.Email.Trim().ToLowerInvariant();
                }

                var user = await _userRepository.GetByEmailAsync(loggingProperties, request.Email, cancellationToken);
                if (user == null)
                {
                    throw AppException.Unauthorized(AppMessage.UserNotFound);
                }

                if (user.IsLocked)
                {
                    throw AppException.Unauthorized(AppMessage.AccountLocked);
                }

                if (user.Status == UserStatus.InActive)
                {
                    throw AppException.Unauthorized(AppMessage.UserNotActive);
                }

                // Clean up previous active OTPs for this user
                await _userOtpRepository.DeleteByUserIdAsync(loggingProperties, user.Id, cancellationToken);

                // Generate, save, and send the new OTP
                await GenerateSaveAndSendOtpAsync(loggingProperties, user, ipAddress, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(ResendOtpAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(ResendOtpAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Validates social ID token, registers user if they do not exist, and returns login response.
        /// </summary>
        public async Task<LoginResponseDto> SocialLoginAsync(LoggingProperties loggingProperties, SocialLoginRequestDto dto, string ipAddress, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(SocialLoginAsync), watch.ElapsedMilliseconds);

                var validator = _socialTokenValidators.FirstOrDefault(v => v.ProviderName.Equals(dto.Provider.ToString(), System.StringComparison.OrdinalIgnoreCase));
                if (validator == null)
                {
                    throw AppException.BadRequest($"Unsupported social login provider: {dto.Provider.ToString()}");
                }

                var userInfo = await validator.ValidateTokenAsync(dto.IdToken, cancellationToken);

                var user = await _userService.GetByEmailAsync(loggingProperties, userInfo.Email, cancellationToken);

                var providerEnum = dto.Provider;

                if (user == null)
                {
                    var nameParts = (userInfo.Name ?? "").Split(' ', 2);
                    var fName = nameParts.Length > 0 ? nameParts[0] : "";
                    var lName = nameParts.Length > 1 ? nameParts[1] : "";

                    var externalUser = _configuration[Constants.SystemUsers.ExternalUser] ?? Guid.Empty.ToString();
                    var externalCompanyId = _configuration[Constants.SystemUsers.ExternalCompanyId] ?? Guid.Empty.ToString();

                    user = new Users
                    {
                        FName = fName,
                        LName = lName,
                        Email = userInfo.Email,
                        Password = string.Empty,
                        Role = UserRole.IndividualUser,
                        Status = UserStatus.Active,
                        IsLocked = false,
                        NumberOfAttempts = 0,
                        PasswordUpdateOn = DateTime.UtcNow,
                        CreatedOn = DateTime.UtcNow,
                        ModifiedOn = DateTime.UtcNow,
                        LastLogin = DateTime.UtcNow,
                        AuthProvider = providerEnum,
                        LinkedProviders = new List<string> { providerEnum.ToString() },
                        ExternalProviderIds = new Dictionary<string, string>
                        {
                            { providerEnum.ToString(), userInfo.ProviderUserId }
                        },
                        ProviderUserId = userInfo.ProviderUserId,
                        ProfilePicture = userInfo.ProfilePicture,
                        CreatedBy = externalUser,
                        ModifiedBy = externalUser,
                        CompanyId = externalCompanyId
                    };

                    await _userService.CreateUserAsync(loggingProperties, user, cancellationToken);
                }
                else
                {
                    if (user.Status == UserStatus.InActive)
                    {
                        throw AppException.Unauthorized(AppMessage.UserNotActive);
                    }

                    if (user.IsLocked)
                    {
                        throw AppException.Unauthorized(AppMessage.AccountLocked);
                    }

                    if (user.Status == UserStatus.IsPending)
                    {
                        user.Status = UserStatus.Active;
                    }

                    // Preserve original AuthProvider; link additional providers cleanly
                    user.LinkedProviders ??= new List<string>();
                    var primaryProvider = user.AuthProvider.ToString();
                    if (!user.LinkedProviders.Contains(primaryProvider))
                    {
                        user.LinkedProviders.Add(primaryProvider);
                    }
                    var currentProvider = providerEnum.ToString();
                    if (!user.LinkedProviders.Contains(currentProvider))
                    {
                        user.LinkedProviders.Add(currentProvider);
                    }

                    user.ExternalProviderIds ??= new Dictionary<string, string>();
                    user.ExternalProviderIds[providerEnum.ToString()] = userInfo.ProviderUserId;
                    user.ProviderUserId ??= userInfo.ProviderUserId;
                    user.ProfilePicture ??= userInfo.ProfilePicture;
                    user.LastLogin = DateTime.UtcNow;
                    user.ModifiedOn = DateTime.UtcNow;
                    await _userRepository.UpdateAsync(loggingProperties, user, cancellationToken);
                }

                return await GenerateAuthResponseAsync(loggingProperties, user, ipAddress, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(SocialLoginAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(SocialLoginAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Resets the user password after verifying the OTP code.
        /// </summary>
        public async Task ResetPasswordAsync(LoggingProperties loggingProperties, ResetPasswordRequestDto request, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(ResetPasswordAsync), watch.ElapsedMilliseconds);

                if (!string.IsNullOrEmpty(request.Email))
                {
                    request.Email = request.Email.Trim().ToLowerInvariant();
                }

                var user = await _userRepository.GetByEmailAsync(loggingProperties, request.Email, cancellationToken);
                if (user == null)
                {
                    throw AppException.Unauthorized(AppMessage.InvalidCredentials);
                }

                if (user.Status == UserStatus.InActive)
                {
                    throw AppException.Unauthorized(AppMessage.UserNotActive);
                }

                // Retrieve active OTP for user
                var userOtp = await _userOtpRepository.GetActiveOtpByUserIdAsync(loggingProperties, user.Id, cancellationToken);
                if (userOtp == null)
                {
                    throw AppException.Unauthorized(AppMessage.InvalidOtp);
                }

                // Validate OTP code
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

                // OTP matches, delete OTP and update password
                await _userOtpRepository.DeleteAsync(loggingProperties, userOtp.Id, cancellationToken);

                var encryptedPassword = _encryption.EncryptString(request.Password);
                user.Password = encryptedPassword;
                user.NumberOfAttempts = 0;
                user.IsLocked = false;
                user.PasswordUpdateOn = DateTime.UtcNow;
                user.ModifiedOn = DateTime.UtcNow;

                await _userRepository.UpdateAsync(loggingProperties, user, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(ResetPasswordAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(ResetPasswordAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Revokes the refresh token and clears the session state.
        /// </summary>
        public async Task LogoutAsync(LoggingProperties loggingProperties, string refreshToken, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(LogoutAsync), watch.ElapsedMilliseconds);

                await _referenceTokenService.RevokeSessionAsync(loggingProperties, refreshToken, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(LogoutAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(LogoutAsync), watch.ElapsedMilliseconds);
            }
        }

        #region Private Methods

        /// <summary>
        /// Generates JWT and Refresh tokens and saves the refresh token to the database.
        /// </summary>
        private async Task<LoginResponseDto> GenerateAuthResponseAsync(LoggingProperties loggingProperties, Users user, string ipAddress, CancellationToken cancellationToken)
        {
            var userDetails = await _userService.GetUserDetailedByIdAsync(loggingProperties, user.Id, cancellationToken);
            var tokenDto = _jwtUtils.GeneratedJwtToken(user);
            var refreshToken = await _jwtUtils.GenerateRefreshTokenAsync(ipAddress, user, cancellationToken: cancellationToken);
            await _refreshTokenRepository.CreateAsync(loggingProperties, refreshToken, cancellationToken);
            var permissions = await _rolePermissionService.GetUserPermissionsAsync(loggingProperties, user.Id, cancellationToken);

            return new LoginResponseDto
            {
                IsTwoFactorRequired = false,
                Token = tokenDto.Token,
                ValidTo = tokenDto.ValidTo,
                RefreshToken = refreshToken.Token,
                Permissions = permissions,
                User = userDetails
            };
        }

        /// <summary>
        /// Generates, saves, and sends a 2FA or email verification OTP.
        /// </summary>
        private async Task GenerateSaveAndSendOtpAsync(LoggingProperties loggingProperties, Users user, string ipAddress, CancellationToken cancellationToken)
        {
            // Generate 6-digit OTP code
            var otp = Random.Shared.Next(100000, 999999).ToString("D6");

            // Save OTP details in separate collection
            var userOtp = new UserOtp
            {
                UserId = user.Id,
                Email = user.Email,
                OtpCode = otp,
                OtpExpiry = DateTime.UtcNow.AddMinutes(5),
                IpAddress = ipAddress,
                Attempts = 0,
                IsUsed = false,
                CreatedOn = DateTime.UtcNow,
                ModifiedOn = DateTime.UtcNow,
            };
            await _userOtpRepository.CreateAsync(loggingProperties, userOtp, cancellationToken);

            // Send email dispatch
            await _emailService.SendOtpEmailAsync(loggingProperties, user.Email, otp, cancellationToken);
        }

        #endregion

    }
}
