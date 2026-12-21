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
    [Route("api/v{version:apiVersion}/Finance/credit-cards")]
    [Authorize]
    public class FinanceCreditCardsController : BaseController
    {
        private readonly ICreditCardService _creditCardService;
        private readonly ILogger _logger;

        public FinanceCreditCardsController(ILoggerProvider loggerHelper, ICreditCardService creditCardService)
        {
            _creditCardService = creditCardService;
            _logger = loggerHelper.GetLogger<FinanceCreditCardsController>();
        }

        /// <summary>
        /// Returns all credit cards for the authenticated user with computed outstanding balance and utilization.
        /// </summary>
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public Task<IActionResult> GetCreditCards(CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(GetCreditCards),
                null,
                HttpStatusCode.OK,
                AppMessage.CreditCardsFetchSuccess,
                lp => _creditCardService.GetCreditCardsAsync(lp, cancellationToken));

        /// <summary>
        /// Registers a new credit card with billing and due dates.
        /// </summary>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public Task<IActionResult> CreateCreditCard([FromBody] CreditCardCreateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(CreateCreditCard),
                new { dto.CardName, dto.BankName },
                HttpStatusCode.Created,
                AppMessage.CreditCardCreateSuccess,
                lp => _creditCardService.CreateCreditCardAsync(lp, dto, cancellationToken));

        /// <summary>
        /// Retrieves a single credit card with its current outstanding balance.
        /// </summary>
        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> GetCreditCardById(string id, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(GetCreditCardById),
                new { id },
                HttpStatusCode.OK,
                AppMessage.CreditCardFetchSuccess,
                lp => _creditCardService.GetCreditCardByIdAsync(lp, id, cancellationToken));

        /// <summary>
        /// Updates credit card details, credit limit, billing/due dates, or active status.
        /// </summary>
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> UpdateCreditCard(string id, [FromBody] CreditCardUpdateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(UpdateCreditCard),
                new { id, dto.CardName },
                HttpStatusCode.OK,
                AppMessage.CreditCardUpdateSuccess,
                lp => _creditCardService.UpdateCreditCardAsync(lp, id, dto, cancellationToken));

        /// <summary>
        /// Deletes a credit card by its ID.
        /// </summary>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> DeleteCreditCard(string id, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(DeleteCreditCard),
                new { id },
                HttpStatusCode.OK,
                AppMessage.CreditCardDeleteSuccess,
                lp => _creditCardService.DeleteCreditCardAsync(lp, id, cancellationToken),
                includeData: false);
    }
}
