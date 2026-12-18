using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.DTOs.ResponseDto;

namespace FinPulse.Application.Interfaces.Services
{
    public interface IMcpAccessTokenService
    {
        Task<CreateMcpTokenResultDto> CreateTokenAsync(LoggingProperties loggingProperties, string userId, CreateMcpTokenRequestDto request, CancellationToken cancellationToken = default);
        Task<List<McpTokenResponseDto>> GetUserTokensAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);
        Task<bool> RevokeTokenAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);
        Task<ValidateMcpTokenResultDto> ValidateTokenAsync(LoggingProperties loggingProperties, string token, CancellationToken cancellationToken = default);
    }
}
