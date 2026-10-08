using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;

namespace taskmanager.Application.Interfaces.Services
{
    public interface IMcpAccessTokenService
    {
        Task<CreateMcpTokenResultDto> CreateTokenAsync(LoggingProperties loggingProperties, string userId, CreateMcpTokenRequestDto request, CancellationToken cancellationToken = default);
        Task<List<McpTokenResponseDto>> GetUserTokensAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);
        Task<bool> RevokeTokenAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);
        Task<ValidateMcpTokenResultDto> ValidateTokenAsync(LoggingProperties loggingProperties, string token, CancellationToken cancellationToken = default);
    }
}
