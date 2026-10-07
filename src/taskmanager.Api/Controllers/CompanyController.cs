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
    [taskmanager.Api.Authorization.Attributes.Authorize(UserRole.SuperAdmin, UserRole.Admin)]
    public class CompanyController : BaseController
    {
        private readonly ICompanyService _companyService;
        private readonly ILogger _logger;

        public CompanyController(ILoggerProvider loggerHelper, ICompanyService companyService)
        {
            _companyService = companyService;
            _logger = loggerHelper.GetLogger<CompanyController>();
        }

        /// <summary>
        /// Registers a new company along with its primary admin user.
        /// Public endpoint.
        /// </summary>
        [taskmanager.Api.Authorization.Attributes.AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> RegisterCompany([FromBody] CompanyRegisterDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { CompanyName = dto.Company.CompanyName, Email = dto.User.Email }, _logger, nameof(RegisterCompany), watch);

                var company = await _companyService.RegisterCompanyAsync(loggingProperties, dto, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.Created;
                response.Message = AppMessage.CompanyCreateSuccess;
                response.Data = company;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(RegisterCompany), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(RegisterCompany), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(RegisterCompany), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Retrieves all companies matching the filter criteria.
        /// Restricted to SuperAdmin users.
        /// </summary>
        [taskmanager.Api.Authorization.Attributes.Authorize(UserRole.SuperAdmin)]
        [ValidatePagination]
        [HttpGet]
        public async Task<IActionResult> GetCompanies([FromQuery] CompanyFilterDto filter, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { SearchQuery = filter.SearchQuery, Status = filter.Status }, _logger, nameof(GetCompanies), watch);

                var companies = await _companyService.GetCompaniesAsync(loggingProperties, filter, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.CompanyFetchSuccess;
                response.Data = companies;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetCompanies), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetCompanies), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetCompanies), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Retrieves a company by its unique identifier.
        /// Restricted to SuperAdmin users.
        /// </summary>
        [taskmanager.Api.Authorization.Attributes.Authorize(UserRole.SuperAdmin)]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetCompanyById(string id, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { id }, _logger, nameof(GetCompanyById), watch);

                var company = await _companyService.GetCompanyByIdAsync(loggingProperties, id, cancellationToken);
                if (company == null)
                {
                    throw AppException.NotFound(string.Format(AppMessage.CompanyNotFoundFormat, id));
                }

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.CompanyFetchSuccess;
                response.Data = company;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetCompanyById), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetCompanyById), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetCompanyById), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Updates an existing company's details along with its primary admin user.
        /// Restricted to SuperAdmin users.
        /// </summary>
        [taskmanager.Api.Authorization.Attributes.Authorize(UserRole.SuperAdmin)]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCompany(string id, [FromBody] CompanyRegisterDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { id, CompanyName = dto.Company.CompanyName, Email = dto.User.Email }, _logger, nameof(UpdateCompany), watch);

                var company = await _companyService.UpdateCompanyAsync(loggingProperties, id, dto, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.CompanyUpdateSuccess;
                response.Data = company;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(UpdateCompany), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(UpdateCompany), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(UpdateCompany), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Updates company settings (branding, contact, address).
        /// Restricted to SuperAdmin and Admin users.
        /// </summary>
        [taskmanager.Api.Authorization.Attributes.Authorize(UserRole.SuperAdmin, UserRole.Admin)]
        [HttpPut("{id}/details")]
        public async Task<IActionResult> UpdateCompanyDetails(string id, [FromBody] CompanyUpdateDetailsDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                var authUser = HttpContext.Items["User"] as AuthUserDto;
                var effectiveCompanyId = authUser?.Role == UserRole.SuperAdmin && !string.IsNullOrEmpty(id)
                    ? id
                    : (!string.IsNullOrEmpty(loggingProperties.CompanyId) ? loggingProperties.CompanyId : id);

                LoggingHelper.LogRequestReceived(loggingProperties, new { effectiveCompanyId, dto.CompanyName, dto.CompanyEmail }, _logger, nameof(UpdateCompanyDetails), watch);

                if (string.IsNullOrEmpty(effectiveCompanyId))
                {
                    throw AppException.BadRequest("Company ID is required or not associated with the user.");
                }

                var company = await _companyService.UpdateCompanyDetailsAsync(loggingProperties, effectiveCompanyId, dto, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.CompanyUpdateSuccess;
                response.Data = company;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(UpdateCompanyDetails), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(UpdateCompanyDetails), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(UpdateCompanyDetails), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Deletes an existing company along with all of its associated users.
        /// Restricted to SuperAdmin users.
        /// </summary>
        [taskmanager.Api.Authorization.Attributes.Authorize(UserRole.SuperAdmin)]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCompany(string id, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { id }, _logger, nameof(DeleteCompany), watch);

                await _companyService.DeleteCompanyAsync(loggingProperties, id, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.CompanyDeleteSuccess;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(DeleteCompany), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(DeleteCompany), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(DeleteCompany), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError });
        }
    }
}
