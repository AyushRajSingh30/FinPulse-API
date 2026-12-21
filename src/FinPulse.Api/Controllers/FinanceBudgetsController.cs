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
    [Route("api/v{version:apiVersion}/Finance/budgets")]
    [Authorize]
    public class FinanceBudgetsController : BaseController
    {
        private readonly IFinanceBudgetService _budgetService;
        private readonly ILogger _logger;

        public FinanceBudgetsController(ILoggerProvider loggerHelper, IFinanceBudgetService budgetService)
        {
            _budgetService = budgetService;
            _logger = loggerHelper.GetLogger<FinanceBudgetsController>();
        }

        /// <summary>
        /// Returns monthly category budgets along with current spending and utilization percentages.
        /// </summary>
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public Task<IActionResult> GetBudgets([FromQuery] int? month, [FromQuery] int? year, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(GetBudgets),
                new { month, year },
                HttpStatusCode.OK,
                AppMessage.BudgetsFetchSuccess,
                lp => _budgetService.GetBudgetsAsync(lp, month, year, cancellationToken));

        /// <summary>
        /// Creates or updates a monthly spending limit for a category.
        /// </summary>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public Task<IActionResult> SetBudget([FromBody] FinanceBudgetCreateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(SetBudget),
                new { dto.Category, dto.MonthlyLimit },
                HttpStatusCode.OK,
                AppMessage.BudgetSaveSuccess,
                lp => _budgetService.SetBudgetAsync(lp, dto, cancellationToken));

        /// <summary>
        /// Deletes a category budget by its ID.
        /// </summary>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> DeleteBudget(string id, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(DeleteBudget),
                new { id },
                HttpStatusCode.OK,
                AppMessage.BudgetDeleteSuccess,
                lp => _budgetService.DeleteBudgetAsync(lp, id, cancellationToken),
                includeData: false);
    }
}
