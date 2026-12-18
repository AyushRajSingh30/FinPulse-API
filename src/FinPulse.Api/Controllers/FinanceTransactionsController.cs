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

        [HttpPost("transactions")]
        public Task<IActionResult> CreateTransaction([FromBody] FinanceTransactionCreateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(CreateTransaction),
                new { dto.Amount, dto.Category, dto.TransactionType },
                HttpStatusCode.Created,
                AppMessage.TransactionCreateSuccess,
                lp => _transactionService.CreateTransactionAsync(lp, dto, cancellationToken));

        [HttpGet("transactions")]
        public Task<IActionResult> GetTransactions([FromQuery] FinanceTransactionFilterDto filter, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(GetTransactions),
                new { filter.PageNumber, filter.PageSize, filter.Category },
                HttpStatusCode.OK,
                AppMessage.TransactionsFetchSuccess,
                lp => _transactionService.GetTransactionsPagedAsync(lp, filter, cancellationToken));

        [HttpGet("transactions/{id}")]
        public Task<IActionResult> GetTransactionById(string id, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(GetTransactionById),
                new { id },
                HttpStatusCode.OK,
                AppMessage.TransactionFetchSuccess,
                lp => _transactionService.GetTransactionByIdAsync(lp, id, cancellationToken));

        [HttpPut("transactions/{id}")]
        public Task<IActionResult> UpdateTransaction(string id, [FromBody] FinanceTransactionUpdateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(UpdateTransaction),
                new { id, dto.Amount },
                HttpStatusCode.OK,
                AppMessage.TransactionUpdateSuccess,
                lp => _transactionService.UpdateTransactionAsync(lp, id, dto, cancellationToken));

        [HttpDelete("transactions/{id}")]
        public Task<IActionResult> DeleteTransaction(string id, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(DeleteTransaction),
                new { id },
                HttpStatusCode.OK,
                AppMessage.TransactionDeleteSuccess,
                lp => _transactionService.DeleteTransactionAsync(lp, id, cancellationToken),
                includeData: false);

        [HttpGet("export")]
        public async Task<IActionResult> ExportTransactions([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate, CancellationToken cancellationToken)
        {
            var loggingProperties = InitializeLoggingProperties();
            var csvBytes = await _transactionService.ExportTransactionsCsvAsync(loggingProperties, startDate, endDate, cancellationToken);
            var filename = $"transactions_{DateTime.UtcNow:yyyyMMdd_HHmm}.csv";
            return File(csvBytes, "text/csv", filename);
        }
    }
}
