using Asp.Versioning;
using taskmanager.Api.Authorization.Attributes;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using taskmanager.Domain.Enums;
using taskmanager.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Net;

namespace taskmanager.Api.Controllers
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/v{version:apiVersion}/[controller]")]
    [taskmanager.Api.Authorization.Attributes.Authorize]
    public class UserController : BaseController
    {
        private readonly IUserService _userService;
        private readonly ILogger _logger;

        public UserController(ILoggerProvider loggerHelper, IUserService userService)
        {
            _userService = userService;
            _logger = loggerHelper.GetLogger<UserController>();
        }

        /// <summary>
        /// Retrieves company details along with its primary user using CompanyId from loggingProperties.
        /// Restricted to SuperAdmin and Admin users.
        /// </summary>
        [taskmanager.Api.Authorization.Attributes.Authorize(UserRole.SuperAdmin, UserRole.Admin)]
        [HttpGet("company")]
        public async Task<IActionResult> GetCompany([FromQuery] UserCompanyFilterDto filter, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                
                LoggingHelper.LogRequestReceived(loggingProperties, filter, _logger, nameof(GetCompany), watch);

                if (string.IsNullOrEmpty(filter.CompanyId) && string.IsNullOrEmpty(filter.UserId))
                {
                    throw AppException.BadRequest("Company ID is required or not associated with the user.");
                }

                var result = await _userService.GetUserCompanyDetailsAsync(loggingProperties, filter, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.CompanyFetchSuccess;
                response.Data = result;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetCompany), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetCompany), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetCompany), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }


        /// <summary>
        /// Invites a user, generating an invite token and sending an email.
        /// Restricted to SuperAdmin and Admin users.
        /// </summary>
        [taskmanager.Api.Authorization.Attributes.Authorize(UserRole.SuperAdmin, UserRole.Admin)]
        [HttpPost("invite")]
        public async Task<IActionResult> InviteUser([FromBody] InviteUserDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { Email = dto.Email }, _logger, nameof(InviteUser), watch);

                await _userService.InviteUserAsync(loggingProperties, dto, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.InviteSentSuccess;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(InviteUser), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(InviteUser), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(InviteUser), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Accepts an invite using a valid token and password.
        /// </summary>
        [Microsoft.AspNetCore.Authorization.AllowAnonymous]
        [HttpPost("accept-invite")]
        public async Task<IActionResult> AcceptInvite([FromBody] AcceptInviteDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { }, _logger, nameof(AcceptInvite), watch);

                var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0";

                await _userService.AcceptInviteAsync(loggingProperties, dto, ipAddress, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.InviteAcceptedSuccess;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(AcceptInvite), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(AcceptInvite), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(AcceptInvite), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Asynchronously retrieves a user by their unique identifier.
        /// </summary>
        [taskmanager.Api.Authorization.Attributes.Authorize]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetUserById(string id, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { id }, _logger, nameof(GetUserById), watch);

                var user = await _userService.GetUserByIdAsync(loggingProperties, id, cancellationToken);
                if (user == null)
                {
                    throw AppException.NotFound(string.Format(AppMessage.UserNotFoundFormat, id));
                }

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.UserFetchSuccess;
                response.Data = user;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetUserById), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetUserById), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetUserById), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Asynchronously retrieves detailed user information by unique identifier.
        /// </summary>
        [taskmanager.Api.Authorization.Attributes.Authorize]
        [HttpGet("detailed/{id}")]
        public async Task<IActionResult> GetUserDetailedById(string id, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { id }, _logger, nameof(GetUserDetailedById), watch);

                var user = await _userService.GetUserDetailedByIdAsync(loggingProperties, id, cancellationToken);
                if (user == null)
                {
                    throw AppException.NotFound(string.Format(AppMessage.UserNotFoundFormat, id));
                }

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.UserFetchSuccess;
                response.Data = user;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetUserDetailedById), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetUserDetailedById), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetUserDetailedById), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Retrieves all users matching the filter criteria.
        /// Restricted to SuperAdmin and Admin users.
        /// </summary>
        [taskmanager.Api.Authorization.Attributes.Authorize(UserRole.SuperAdmin, UserRole.Admin)]
        [ValidatePagination]
        [HttpGet]
        public async Task<IActionResult> GetUsers([FromQuery] UserFilterDto filter, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { SearchQuery = filter.SearchQuery, Role = filter.Role, Status = filter.Status, CompanyId = filter.CompanyId }, _logger, nameof(GetUsers), watch);

                var listResponse = await _userService.GetUsersAsync(loggingProperties, filter, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.UserFetchSuccess;
                response.Data = listResponse;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetUsers), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetUsers), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetUsers), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Asynchronously updates an existing user, verifying email uniqueness if altered.
        /// </summary>
        [taskmanager.Api.Authorization.Attributes.Authorize]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(string id, [FromBody] UserUpdateDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { Email = dto.Email }, _logger, nameof(UpdateUser), watch);

                var userDetails = await _userService.UpdateUserAsync(loggingProperties, id, dto, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.UserUpdateSuccess;
                response.Data = userDetails;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(UpdateUser), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(UpdateUser), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(UpdateUser), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }


        /// <summary>
        /// Asynchronously deletes an existing user by their unique identifier.
        /// </summary>
        [taskmanager.Api.Authorization.Attributes.Authorize]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(string id, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { userId = id }, _logger, nameof(DeleteUser), watch);

                await _userService.DeleteUserAsync(loggingProperties, id, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.UserDeleteSuccess;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(DeleteUser), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(DeleteUser), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(DeleteUser), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError });
        }
    }
}
