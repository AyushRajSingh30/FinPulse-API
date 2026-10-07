using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Entities;

namespace taskmanager.Application.Services
{
    using ILogger = Serilog.ILogger;

    public class McpAccessTokenService : IMcpAccessTokenService
    {
        private readonly IMcpAccessTokenRepository _mcpAccessTokenRepository;
        private readonly IUserRepository _userRepository;
        private readonly IJwtUtils _jwtUtils;
        private readonly ILogger _logger;

        public McpAccessTokenService(
            IMcpAccessTokenRepository mcpAccessTokenRepository,
            IUserRepository userRepository,
            IJwtUtils jwtUtils,
            ILoggerProvider loggerProvider)
        {
            _mcpAccessTokenRepository = mcpAccessTokenRepository;
            _userRepository = userRepository;
            _jwtUtils = jwtUtils;
            _logger = loggerProvider.GetLogger<McpAccessTokenService>();
        }

        public async Task<CreateMcpTokenResultDto> CreateTokenAsync(
            LoggingProperties loggingProperties,
            string userId,
            CreateMcpTokenRequestDto request,
            CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(CreateTokenAsync), watch.ElapsedMilliseconds);

                // 1. Generate 32 cryptographically secure random bytes
                var randomBytes = new byte[32];
                using (var rng = RandomNumberGenerator.Create())
                {
                    rng.GetBytes(randomBytes);
                }
                var rawHex = Convert.ToHexString(randomBytes).ToLowerInvariant();
                var rawToken = $"mcp_live_{rawHex}";

                // 2. Compute SHA-256 hash
                var tokenHash = ComputeSha256(rawToken);

                // 3. Create masked prefix preview (e.g., mcp_live_...3a4f)
                var prefixSuffix = rawToken.Length > 4 ? rawToken[^4..] : rawToken;
                var tokenPrefix = $"mcp_live_••••••{prefixSuffix}";

                var expiryDays = request.ExpiryDays > 0 ? request.ExpiryDays : 30;
                var expiresAt = DateTime.UtcNow.AddDays(expiryDays);

                var entity = new McpAccessToken
                {
                    UserId = userId,
                    Name = request.Name.Trim(),
                    TokenHash = tokenHash,
                    TokenPrefix = tokenPrefix,
                    Scopes = request.Scopes != null && request.Scopes.Count > 0 ? request.Scopes : new List<string> { "all" },
                    ExpiresAt = expiresAt,
                    IsRevoked = false,
                    CreatedOn = DateTime.UtcNow,
                    ModifiedOn = DateTime.UtcNow,
                    CreatedBy = userId
                };

                await _mcpAccessTokenRepository.CreateAsync(loggingProperties, entity, cancellationToken);

                return new CreateMcpTokenResultDto
                {
                    Id = entity.Id,
                    Name = entity.Name,
                    Token = rawToken,
                    TokenPrefix = entity.TokenPrefix,
                    Scopes = entity.Scopes,
                    ExpiresAt = entity.ExpiresAt,
                    CreatedOn = entity.CreatedOn
                };
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(CreateTokenAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(CreateTokenAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<List<McpTokenResponseDto>> GetUserTokensAsync(
            LoggingProperties loggingProperties,
            string userId,
            CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetUserTokensAsync), watch.ElapsedMilliseconds);

                var tokens = await _mcpAccessTokenRepository.GetByUserIdAsync(loggingProperties, userId, cancellationToken);

                return tokens.Select(t => new McpTokenResponseDto
                {
                    Id = t.Id,
                    Name = t.Name,
                    TokenPrefix = t.TokenPrefix,
                    Scopes = t.Scopes,
                    ExpiresAt = t.ExpiresAt,
                    LastUsedAt = t.LastUsedAt,
                    IsRevoked = t.IsRevoked,
                    CreatedOn = t.CreatedOn
                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetUserTokensAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetUserTokensAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<bool> RevokeTokenAsync(
            LoggingProperties loggingProperties,
            string id,
            string userId,
            CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(RevokeTokenAsync), watch.ElapsedMilliseconds);

                return await _mcpAccessTokenRepository.RevokeAsync(loggingProperties, id, userId, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(RevokeTokenAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(RevokeTokenAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<ValidateMcpTokenResultDto> ValidateTokenAsync(
            LoggingProperties loggingProperties,
            string rawToken,
            CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(ValidateTokenAsync), watch.ElapsedMilliseconds);

                if (string.IsNullOrWhiteSpace(rawToken))
                {
                    return new ValidateMcpTokenResultDto { IsValid = false, ErrorMessage = "Token cannot be empty" };
                }

                var tokenHash = ComputeSha256(rawToken.Trim());
                var entity = await _mcpAccessTokenRepository.GetByTokenHashAsync(loggingProperties, tokenHash, cancellationToken);

                if (entity == null)
                {
                    return new ValidateMcpTokenResultDto { IsValid = false, ErrorMessage = "Invalid token" };
                }

                if (entity.IsRevoked)
                {
                    return new ValidateMcpTokenResultDto { IsValid = false, ErrorMessage = "Token has been revoked" };
                }

                if (entity.IsExpired)
                {
                    return new ValidateMcpTokenResultDto { IsValid = false, ErrorMessage = "Token has expired" };
                }

                // Fire-and-forget last used update
                _ = _mcpAccessTokenRepository.UpdateLastUsedAsync(loggingProperties, entity.Id, cancellationToken);

                // Fetch user to issue short-lived acting JWT for internal tool execution
                string? jwtToken = null;
                var userAccount = await _userRepository.GetByIdAsync(loggingProperties, entity.UserId, cancellationToken);
                if (userAccount != null)
                {
                    var tokenDto = _jwtUtils.GeneratedJwtToken(userAccount);
                    jwtToken = tokenDto?.Token;
                }

                return new ValidateMcpTokenResultDto
                {
                    IsValid = true,
                    UserId = entity.UserId,
                    TokenName = entity.Name,
                    Scopes = entity.Scopes,
                    JwtToken = jwtToken
                };
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(ValidateTokenAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(ValidateTokenAsync), watch.ElapsedMilliseconds);
            }
        }

        private static string ComputeSha256(string input)
        {
            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }
    }
}
