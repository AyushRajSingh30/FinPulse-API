using leadtracker.Application.DTOs.Common;
using leadtracker.Application.DTOs.ResponseDto;
using leadtracker.Application.Interfaces.Repositories;
using leadtracker.Application.Interfaces.Services;
using leadtracker.Application.Logging;
using leadtracker.Domain.Common;
using leadtracker.Domain.Enums;
using leadtracker.Domain.Exceptions;
using System.Diagnostics;

namespace leadtracker.Application.Services
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = leadtracker.Application.Interfaces.Services.ILoggerProvider;

    public class ReferenceTokenService : IReferenceTokenService
    {
        private readonly IRefreshTokenRepository _refreshTokenRepository;
        private readonly IUserRepository _userRepository;
        private readonly ICompanyRepository _companyRepository;
        private readonly IJwtUtils _jwtUtils;
        private readonly ILogger _logger;
        private readonly IRolePermissionService _rolePermissionService;
        private readonly AutoMapper.IMapper _mapper;

        public ReferenceTokenService(
            IRefreshTokenRepository refreshTokenRepository,
            IUserRepository userRepository,
            ICompanyRepository companyRepository,
            IJwtUtils jwtUtils,
            ILoggerProvider logger,
            IRolePermissionService rolePermissionService,
            AutoMapper.IMapper mapper)
        {
            _refreshTokenRepository = refreshTokenRepository;
            _userRepository = userRepository;
            _companyRepository = companyRepository;
            _jwtUtils = jwtUtils;
            _logger = logger.GetLogger<ReferenceTokenService>();
            _rolePermissionService = rolePermissionService;
            _mapper = mapper;
        }

        /// <summary>
        /// Validates an active refresh token, revokes it, and generates a new access token and rotated refresh token.
        /// </summary>
        public async Task<LoginResponseDto> RefreshSessionAsync(LoggingProperties loggingProperties, string token, string ipAddress, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(RefreshSessionAsync), watch.ElapsedMilliseconds);

                var refreshToken = await _refreshTokenRepository.GetByTokenAsync(loggingProperties, token, cancellationToken);
                if (refreshToken == null || refreshToken.IsExpired)
                {
                    throw AppException.Unauthorized(AppMessage.InvalidSession);
                }

                var user = await _userRepository.GetByIdAsync(loggingProperties, refreshToken.UserId, cancellationToken);
                if (user == null || user.IsLocked || user.Status != UserStatus.Active)
                {
                    throw AppException.Unauthorized(AppMessage.UserAccountLockedOrNotFound);
                }

                // Revoke old refresh token (Token Rotation)
                await _refreshTokenRepository.DeleteByTokenAsync(loggingProperties, token, cancellationToken);

                // Generate new access & refresh token pair
                var tokenDto = _jwtUtils.GeneratedJwtToken(user);
                var newRefreshToken = await _jwtUtils.GenerateRefreshTokenAsync(ipAddress, user, refreshToken.Expires, cancellationToken);
                await _refreshTokenRepository.CreateAsync(loggingProperties, newRefreshToken, cancellationToken);
                var permissions = await _rolePermissionService.GetUserPermissionsAsync(loggingProperties, user.Id, cancellationToken);

                var userDto = _mapper.Map<UserResponseDto>(user);
                if (!string.IsNullOrEmpty(user.CompanyId))
                {
                    var company = await _companyRepository.GetByIdAsync(loggingProperties, user.CompanyId, cancellationToken);
                    if (company != null)
                    {
                        userDto.CompanyName = company.CompanyName;
                    }
                }

                return new LoginResponseDto
                {
                    IsTwoFactorRequired = false,
                    Token = tokenDto.Token,
                    ValidTo = tokenDto.ValidTo,
                    RefreshToken = newRefreshToken.Token,
                    Permissions = permissions,
                    User = userDto
                };
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(RefreshSessionAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(RefreshSessionAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Revokes (deletes) a refresh token from the database.
        /// </summary>
        public async Task RevokeSessionAsync(LoggingProperties loggingProperties, string token, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(RevokeSessionAsync), watch.ElapsedMilliseconds);

                await _refreshTokenRepository.DeleteByTokenAsync(loggingProperties, token, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(RevokeSessionAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(RevokeSessionAsync), watch.ElapsedMilliseconds);
            }
        }
    }
}
