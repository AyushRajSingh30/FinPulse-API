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
using taskmanager.Domain.Common;
using taskmanager.Domain.Exceptions;

namespace taskmanager.Api.Controllers
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/v{version:apiVersion}/[controller]")]
    [Authorize]
    public class FinanceController : BaseController
    {
        private readonly IFinanceService _financeService;
        private readonly ILogger _logger;

        public FinanceController(ILoggerProvider loggerHelper, IFinanceService financeService)
        {
            _financeService = financeService;
            _logger = loggerHelper.GetLogger<FinanceController>();
        }

        #region Transactions

        [HttpPost("transactions")]
        public async Task<IActionResult> CreateTransaction([FromBody] FinanceTransactionCreateDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { dto.Amount, dto.Category, dto.TransactionType }, _logger, nameof(CreateTransaction), watch);

                var result = await _financeService.CreateTransactionAsync(loggingProperties, dto, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.Created;
                response.Message = AppMessage.TransactionCreateSuccess;
                response.Data = result;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(CreateTransaction), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(CreateTransaction), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(CreateTransaction), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        [HttpGet("transactions")]
        public async Task<IActionResult> GetTransactions([FromQuery] FinanceTransactionFilterDto filter, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { filter.PageNumber, filter.PageSize, filter.Category }, _logger, nameof(GetTransactions), watch);

                var result = await _financeService.GetTransactionsPagedAsync(loggingProperties, filter, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.TransactionsFetchSuccess;
                response.Data = result;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetTransactions), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetTransactions), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetTransactions), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        [HttpGet("transactions/{id}")]
        public async Task<IActionResult> GetTransactionById(string id, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { id }, _logger, nameof(GetTransactionById), watch);

                var result = await _financeService.GetTransactionByIdAsync(loggingProperties, id, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.TransactionFetchSuccess;
                response.Data = result;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetTransactionById), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetTransactionById), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetTransactionById), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        [HttpPut("transactions/{id}")]
        public async Task<IActionResult> UpdateTransaction(string id, [FromBody] FinanceTransactionUpdateDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { id, dto.Amount }, _logger, nameof(UpdateTransaction), watch);

                var result = await _financeService.UpdateTransactionAsync(loggingProperties, id, dto, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.TransactionUpdateSuccess;
                response.Data = result;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(UpdateTransaction), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(UpdateTransaction), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(UpdateTransaction), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        [HttpDelete("transactions/{id}")]
        public async Task<IActionResult> DeleteTransaction(string id, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { id }, _logger, nameof(DeleteTransaction), watch);

                await _financeService.DeleteTransactionAsync(loggingProperties, id, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.TransactionDeleteSuccess;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(DeleteTransaction), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(DeleteTransaction), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(DeleteTransaction), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        [HttpGet("export")]
        public async Task<IActionResult> ExportTransactions([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate, CancellationToken cancellationToken)
        {
            var loggingProperties = InitializeLoggingProperties();
            var csvBytes = await _financeService.ExportTransactionsCsvAsync(loggingProperties, startDate, endDate, cancellationToken);
            var filename = $"transactions_{DateTime.UtcNow:yyyyMMdd_HHmm}.csv";
            return File(csvBytes, "text/csv", filename);
        }

        #endregion

        #region Credit Cards

        [HttpGet("credit-cards")]
        public async Task<IActionResult> GetCreditCards(CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                var result = await _financeService.GetCreditCardsAsync(loggingProperties, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.CreditCardsFetchSuccess;
                response.Data = result;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetCreditCards), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetCreditCards), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetCreditCards), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        [HttpPost("credit-cards")]
        public async Task<IActionResult> CreateCreditCard([FromBody] CreditCardCreateDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                var result = await _financeService.CreateCreditCardAsync(loggingProperties, dto, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.Created;
                response.Message = AppMessage.CreditCardCreateSuccess;
                response.Data = result;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(CreateCreditCard), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(CreateCreditCard), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(CreateCreditCard), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        [HttpGet("credit-cards/{id}")]
        public async Task<IActionResult> GetCreditCardById(string id, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                var result = await _financeService.GetCreditCardByIdAsync(loggingProperties, id, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.CreditCardFetchSuccess;
                response.Data = result;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetCreditCardById), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetCreditCardById), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetCreditCardById), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        [HttpPut("credit-cards/{id}")]
        public async Task<IActionResult> UpdateCreditCard(string id, [FromBody] CreditCardUpdateDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                var result = await _financeService.UpdateCreditCardAsync(loggingProperties, id, dto, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.CreditCardUpdateSuccess;
                response.Data = result;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(UpdateCreditCard), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(UpdateCreditCard), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(UpdateCreditCard), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        [HttpDelete("credit-cards/{id}")]
        public async Task<IActionResult> DeleteCreditCard(string id, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                await _financeService.DeleteCreditCardAsync(loggingProperties, id, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.CreditCardDeleteSuccess;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(DeleteCreditCard), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(DeleteCreditCard), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(DeleteCreditCard), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        #endregion

        #region Categories

        [HttpGet("categories")]
        public async Task<IActionResult> GetCategories(CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                var result = await _financeService.GetCategoriesAsync(loggingProperties, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.FinanceCategoriesFetchSuccess;
                response.Data = result;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetCategories), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetCategories), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetCategories), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        [HttpPost("categories")]
        public async Task<IActionResult> CreateCategory([FromBody] FinanceCategoryCreateDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                var result = await _financeService.CreateCategoryAsync(loggingProperties, dto, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.Created;
                response.Message = AppMessage.FinanceCategoryCreateSuccess;
                response.Data = result;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(CreateCategory), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(CreateCategory), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(CreateCategory), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        [HttpDelete("categories/{id}")]
        public async Task<IActionResult> DeleteCategory(string id, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                await _financeService.DeleteCategoryAsync(loggingProperties, id, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.FinanceCategoryDeleteSuccess;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(DeleteCategory), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(DeleteCategory), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(DeleteCategory), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        #endregion

        #region Budgets

        [HttpGet("budgets")]
        public async Task<IActionResult> GetBudgets([FromQuery] int? month, [FromQuery] int? year, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                var result = await _financeService.GetBudgetsAsync(loggingProperties, month, year, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.BudgetsFetchSuccess;
                response.Data = result;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetBudgets), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetBudgets), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetBudgets), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        [HttpPost("budgets")]
        public async Task<IActionResult> SetBudget([FromBody] FinanceBudgetCreateDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                var result = await _financeService.SetBudgetAsync(loggingProperties, dto, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.BudgetSaveSuccess;
                response.Data = result;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(SetBudget), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(SetBudget), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(SetBudget), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        [HttpDelete("budgets/{id}")]
        public async Task<IActionResult> DeleteBudget(string id, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                await _financeService.DeleteBudgetAsync(loggingProperties, id, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.BudgetDeleteSuccess;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(DeleteBudget), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(DeleteBudget), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(DeleteBudget), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        #endregion

        #region Recurring Transactions

        [HttpGet("recurring")]
        public async Task<IActionResult> GetRecurringTransactions(CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                var result = await _financeService.GetRecurringTransactionsAsync(loggingProperties, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.RecurringTransactionsFetchSuccess;
                response.Data = result;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetRecurringTransactions), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetRecurringTransactions), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetRecurringTransactions), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        [HttpPost("recurring")]
        public async Task<IActionResult> CreateRecurringTransaction([FromBody] RecurringTransactionCreateDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                var result = await _financeService.CreateRecurringTransactionAsync(loggingProperties, dto, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.Created;
                response.Message = AppMessage.RecurringTransactionCreateSuccess;
                response.Data = result;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(CreateRecurringTransaction), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(CreateRecurringTransaction), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(CreateRecurringTransaction), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        [HttpDelete("recurring/{id}")]
        public async Task<IActionResult> DeleteRecurringTransaction(string id, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                await _financeService.DeleteRecurringTransactionAsync(loggingProperties, id, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.RecurringTransactionDeleteSuccess;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(DeleteRecurringTransaction), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(DeleteRecurringTransaction), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(DeleteRecurringTransaction), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        #endregion

        #region Analytics & Dashboards

        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboard([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                var result = await _financeService.GetDashboardAsync(loggingProperties, startDate, endDate, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.FinanceDashboardAnalyticsSuccess;
                response.Data = result;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetDashboard), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetDashboard), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetDashboard), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        [HttpGet("monthly-summary")]
        public async Task<IActionResult> GetMonthlySummary([FromQuery] int? month, [FromQuery] int? year, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                var now = DateTime.UtcNow;
                var targetMonth = month ?? now.Month;
                var targetYear = year ?? now.Year;

                var result = await _financeService.GetMonthlySummaryAsync(loggingProperties, targetMonth, targetYear, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.FinanceMonthlySummarySuccess;
                response.Data = result;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetMonthlySummary), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetMonthlySummary), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetMonthlySummary), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        [HttpGet("yearly-summary")]
        public async Task<IActionResult> GetYearlySummary([FromQuery] int? year, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                var targetYear = year ?? DateTime.UtcNow.Year;
                var result = await _financeService.GetYearlySummaryAsync(loggingProperties, targetYear, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.FinanceYearlySummarySuccess;
                response.Data = result;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetYearlySummary), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetYearlySummary), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetYearlySummary), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        [HttpGet("category-summary")]
        public async Task<IActionResult> GetCategorySummary([FromQuery] int? month, [FromQuery] int? year, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                var result = await _financeService.GetCategorySummaryAsync(loggingProperties, month, year, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.FinanceCategorySummarySuccess;
                response.Data = result;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetCategorySummary), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetCategorySummary), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetCategorySummary), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        [HttpGet("payment-method-summary")]
        public async Task<IActionResult> GetPaymentMethodSummary([FromQuery] int? month, [FromQuery] int? year, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                var result = await _financeService.GetPaymentMethodSummaryAsync(loggingProperties, month, year, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.FinancePaymentMethodSummarySuccess;
                response.Data = result;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetPaymentMethodSummary), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetPaymentMethodSummary), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetPaymentMethodSummary), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        #endregion
    }
}
