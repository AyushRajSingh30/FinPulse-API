using Asp.Versioning;
using LeadTracker.Exceptions;
using LeadTracker.Logging;
using LeadTracker.Model.ResponseDto;
using LeadTracker.Model.RequestDto;
using LeadTracker.Services.Interface;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Net;
using leadtracker.Api.Common;
using leadtracker.Api.Authorization.Attributes;
using Microsoft.AspNetCore.Authorization;

namespace LeadTracker.Controllers
{
    //using AllowAnonymousAttribute = leadtracker.Api.Authorization.Attributes;
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = Logging.ILoggerProvider;

    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/v{version:apiVersion}/[controller]")]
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
        /// </summary>
        [leadtracker.Api.Authorization.Attributes.AllowAnonymous]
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
        /// </summary>
        [leadtracker.Api.Authorization.Attributes.Authorize]
        [HttpGet]
        public async Task<IActionResult> GetCompanies([FromQuery] CompanyFilterDto filter, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { CompanyName = filter.CompanyName, Email = filter.CompanyEmail, Status = filter.Status }, _logger, nameof(GetCompanies), watch);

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
        /// </summary>
        [leadtracker.Api.Authorization.Attributes.Authorize]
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
        /// </summary>
        [leadtracker.Api.Authorization.Attributes.Authorize]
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
        /// Deletes an existing company along with all of its associated users.
        /// </summary>
        [leadtracker.Api.Authorization.Attributes.Authorize]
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
