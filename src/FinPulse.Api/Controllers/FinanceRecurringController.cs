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
    [Route("api/v{version:apiVersion}/Finance/recurring")]
    [Authorize]
    public class FinanceRecurringController : BaseController
    {
        private readonly IRecurringTransactionService _recurringService;
        private readonly ILogger _logger;

        public FinanceRecurringController(ILoggerProvider loggerHelper, IRecurringTransactionService recurringService)
        {
            _recurringService = recurringService;
            _logger = loggerHelper.GetLogger<FinanceRecurringController>();
        }

        /// <summary>
        /// Returns all recurring transaction rules configured by the authenticated user.
        /// </summary>
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public Task<IActionResult> GetRecurringTransactions(CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(GetRecurringTransactions),
                null,
                HttpStatusCode.OK,
                AppMessage.RecurringTransactionsFetchSuccess,
                lp => _recurringService.GetRecurringTransactionsAsync(lp, cancellationToken));

        /// <summary>
        /// Creates a new recurring expense, income, or investment rule.
        /// </summary>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public Task<IActionResult> CreateRecurringTransaction([FromBody] RecurringTransactionCreateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(CreateRecurringTransaction),
                new { dto.Category, dto.Amount },
                HttpStatusCode.Created,
                AppMessage.RecurringTransactionCreateSuccess,
                lp => _recurringService.CreateRecurringTransactionAsync(lp, dto, cancellationToken));

        /// <summary>
        /// Deletes a recurring transaction rule by its ID.
        /// </summary>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> DeleteRecurringTransaction(string id, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(DeleteRecurringTransaction),
                new { id },
                HttpStatusCode.OK,
                AppMessage.RecurringTransactionDeleteSuccess,
                lp => _recurringService.DeleteRecurringTransactionAsync(lp, id, cancellationToken),
                includeData: false);
    }
}
