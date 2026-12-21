using System.Net;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using FinPulse.Api.Authorization.Attributes;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.Interfaces.Services;
using FinPulse.Domain.Common;

namespace FinPulse.Api.Controllers
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = FinPulse.Application.Interfaces.Services.ILoggerProvider;

    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/v{version:apiVersion}/Finance")]
    [Authorize]
    public class FinanceTransactionsController : BaseController
    {
        private readonly IFinanceTransactionService _transactionService;
        private readonly ILogger _logger;

        public FinanceTransactionsController(ILoggerProvider loggerHelper, IFinanceTransactionService transactionService)
        {
            _transactionService = transactionService;
            _logger = loggerHelper.GetLogger<FinanceTransactionsController>();
        }

        /// <summary>
        /// Records a new Expense, Income, Investment, Transfer, or Credit Card Payment transaction.
        /// </summary>
        [HttpPost("transactions")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public Task<IActionResult> CreateTransaction([FromBody] FinanceTransactionCreateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(CreateTransaction),
                new { dto.Amount, dto.Category, dto.TransactionType },
                HttpStatusCode.Created,
                AppMessage.TransactionCreateSuccess,
                lp => _transactionService.CreateTransactionAsync(lp, dto, cancellationToken));

        /// <summary>
        /// Returns paginated, filtered, and sorted transactions for the authenticated user.
        /// </summary>
        [HttpGet("transactions")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public Task<IActionResult> GetTransactions([FromQuery] FinanceTransactionFilterDto filter, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(GetTransactions),
                new { filter.PageNumber, filter.PageSize, filter.Category },
                HttpStatusCode.OK,
                AppMessage.TransactionsFetchSuccess,
                lp => _transactionService.GetTransactionsPagedAsync(lp, filter, cancellationToken));

        /// <summary>
        /// Retrieves a single transaction by its ID.
        /// </summary>
        [HttpGet("transactions/{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> GetTransactionById(string id, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(GetTransactionById),
                new { id },
                HttpStatusCode.OK,
                AppMessage.TransactionFetchSuccess,
                lp => _transactionService.GetTransactionByIdAsync(lp, id, cancellationToken));

        /// <summary>
        /// Updates an existing transaction record.
        /// </summary>
        [HttpPut("transactions/{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> UpdateTransaction(string id, [FromBody] FinanceTransactionUpdateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(UpdateTransaction),
                new { id, dto.Amount },
                HttpStatusCode.OK,
                AppMessage.TransactionUpdateSuccess,
                lp => _transactionService.UpdateTransactionAsync(lp, id, dto, cancellationToken));

        /// <summary>
        /// Deletes a transaction by its ID.
        /// </summary>
        [HttpDelete("transactions/{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> DeleteTransaction(string id, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(DeleteTransaction),
                new { id },
                HttpStatusCode.OK,
                AppMessage.TransactionDeleteSuccess,
                lp => _transactionService.DeleteTransactionAsync(lp, id, cancellationToken),
                includeData: false);

        /// <summary>
        /// Exports transactions within an optional date range as a CSV file.
        /// </summary>
        [HttpGet("export")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> ExportTransactions([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate, CancellationToken cancellationToken)
        {
            var loggingProperties = InitializeLoggingProperties();
            var csvBytes = await _transactionService.ExportTransactionsCsvAsync(loggingProperties, startDate, endDate, cancellationToken);
            var filename = $"transactions_{DateTime.UtcNow:yyyyMMdd_HHmm}.csv";
            return File(csvBytes, "text/csv", filename);
        }
    }
}
