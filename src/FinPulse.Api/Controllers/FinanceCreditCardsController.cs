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

        [HttpGet]
        public Task<IActionResult> GetCreditCards(CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(GetCreditCards),
                null,
                HttpStatusCode.OK,
                AppMessage.CreditCardsFetchSuccess,
                lp => _creditCardService.GetCreditCardsAsync(lp, cancellationToken));

        [HttpPost]
        public Task<IActionResult> CreateCreditCard([FromBody] CreditCardCreateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(CreateCreditCard),
                new { dto.CardName, dto.BankName },
                HttpStatusCode.Created,
                AppMessage.CreditCardCreateSuccess,
                lp => _creditCardService.CreateCreditCardAsync(lp, dto, cancellationToken));

        [HttpGet("{id}")]
        public Task<IActionResult> GetCreditCardById(string id, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(GetCreditCardById),
                new { id },
                HttpStatusCode.OK,
                AppMessage.CreditCardFetchSuccess,
                lp => _creditCardService.GetCreditCardByIdAsync(lp, id, cancellationToken));

        [HttpPut("{id}")]
        public Task<IActionResult> UpdateCreditCard(string id, [FromBody] CreditCardUpdateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(UpdateCreditCard),
                new { id, dto.CardName },
                HttpStatusCode.OK,
                AppMessage.CreditCardUpdateSuccess,
                lp => _creditCardService.UpdateCreditCardAsync(lp, id, dto, cancellationToken));

        [HttpDelete("{id}")]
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
