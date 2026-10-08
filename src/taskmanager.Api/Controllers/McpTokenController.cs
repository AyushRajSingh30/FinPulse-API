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

namespace taskmanager.Api.Controllers
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/v{version:apiVersion}/[controller]")]
    [Authorize]
    public class McpTokenController : BaseController
    {
        private readonly IMcpAccessTokenService _mcpAccessTokenService;
        private readonly ILogger _logger;

        public McpTokenController(ILoggerProvider loggerProvider, IMcpAccessTokenService mcpAccessTokenService)
        {
            _mcpAccessTokenService = mcpAccessTokenService;
            _logger = loggerProvider.GetLogger<McpTokenController>();
        }

        /// <summary>
        /// Retrieves all MCP access tokens created by the currently authenticated user.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetUserTokens(CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, null, _logger, nameof(GetUserTokens), watch);

                var tokens = await _mcpAccessTokenService.GetUserTokensAsync(loggingProperties, loggingProperties.UserID, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = "MCP tokens retrieved successfully.";
                response.Data = tokens;
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetUserTokens), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetUserTokens), watch);
            }

            return StatusCode(response.StatusCode, response);
        }

        /// <summary>
        /// Creates a new MCP access token with the specified name, lifetime, and scopes.
        /// The full secret token is returned in the response and is only displayed once.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreateToken([FromBody] CreateMcpTokenRequestDto request, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { request.Name, request.ExpiryDays }, _logger, nameof(CreateToken), watch);

                if (!ModelState.IsValid)
                {
                    response.StatusCode = (int)HttpStatusCode.BadRequest;
                    response.Message = "Validation failed.";
                    response.Data = ModelState;
                    return StatusCode(response.StatusCode, response);
                }

                var result = await _mcpAccessTokenService.CreateTokenAsync(loggingProperties, loggingProperties.UserID, request, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.Created;
                response.Message = "MCP access token created successfully.";
                response.Data = result;
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(CreateToken), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(CreateToken), watch);
            }

            return StatusCode(response.StatusCode, response);
        }

        /// <summary>
        /// Revokes an MCP access token belonging to the current user.
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> RevokeToken(string id, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { id }, _logger, nameof(RevokeToken), watch);

                var success = await _mcpAccessTokenService.RevokeTokenAsync(loggingProperties, id, loggingProperties.UserID, cancellationToken);

                if (success)
                {
                    response.StatusCode = (int)HttpStatusCode.OK;
                    response.Message = "MCP access token revoked successfully.";
                    response.Data = true;
                }
                else
                {
                    response.StatusCode = (int)HttpStatusCode.NotFound;
                    response.Message = "Token not found or already revoked.";
                }
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(RevokeToken), _logger);
                response.StatusCode = (int)HttpStatusCode.InternalServerError;
                response.Message = ex.Message;
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(RevokeToken), watch);
            }

            return StatusCode(response.StatusCode, response);
        }

        /// <summary>
        /// Validates a raw MCP token. Used internally by the MCP server endpoint.
        /// </summary>
        [HttpPost("validate")]
        [AllowAnonymous]
        public async Task<IActionResult> ValidateToken([FromBody] ValidateMcpTokenRequestDto request, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                var result = await _mcpAccessTokenService.ValidateTokenAsync(loggingProperties, request.Token, cancellationToken);

                response.StatusCode = result.IsValid ? (int)HttpStatusCode.OK : (int)HttpStatusCode.Unauthorized;
                response.Message = result.IsValid ? "Token is valid." : (result.ErrorMessage ?? "Invalid token.");
                response.Data = result;
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(ValidateToken), _logger);
                response.StatusCode = (int)HttpStatusCode.InternalServerError;
                response.Message = ex.Message;
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(ValidateToken), watch);
            }

            return StatusCode(response.StatusCode, response);
        }
    }
}
