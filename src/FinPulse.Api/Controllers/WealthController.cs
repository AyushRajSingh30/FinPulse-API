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
    [Route("api/v{version:apiVersion}/[controller]")]
    [Authorize]
    public class WealthController : BaseController
    {
        private readonly IWealthService _wealthService;
        private readonly ILogger _logger;

        public WealthController(ILoggerProvider loggerHelper, IWealthService wealthService)
        {
            _wealthService = wealthService;
            _logger = loggerHelper.GetLogger<WealthController>();
        }

        /// <summary>
        /// Returns all investments, verified vs. estimated valuations, asset allocation, and financial goal progress.
        /// </summary>
        [HttpGet("dashboard")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(GetDashboard), null, HttpStatusCode.OK, AppMessage.WealthDashboardFetchSuccess,
                lp => _wealthService.GetWealthDashboardAsync(lp, cancellationToken));

        /// <summary>
        /// Creates a new investment (FD, RD, Mutual Fund, Stocks/ETF, PPF, EPF, Gold, Bank Balance, or Other).
        /// </summary>
        [HttpPost("investments")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public Task<IActionResult> CreateInvestment([FromBody] InvestmentCreateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(CreateInvestment), new { dto.InvestmentName, dto.AssetType },
                HttpStatusCode.Created, AppMessage.InvestmentCreateSuccess,
                lp => _wealthService.CreateInvestmentAsync(lp, dto, cancellationToken));

        /// <summary>
        /// Updates an investment's valuation, rate, tenure, goal link, or status.
        /// </summary>
        [HttpPut("investments/{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> UpdateInvestment(string id, [FromBody] InvestmentUpdateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(UpdateInvestment), new { id, dto.InvestmentName },
                HttpStatusCode.OK, AppMessage.InvestmentUpdateSuccess,
                lp => _wealthService.UpdateInvestmentAsync(lp, id, dto, cancellationToken));

        /// <summary>
        /// Deletes an investment record for the authenticated user.
        /// </summary>
        [HttpDelete("investments/{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> DeleteInvestment(string id, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(DeleteInvestment), new { id },
                HttpStatusCode.OK, AppMessage.InvestmentDeleteSuccess,
                lp => _wealthService.DeleteInvestmentAsync(lp, id, cancellationToken), includeData: false);

        /// <summary>
        /// Creates a financial goal whose progress is automatically computed from linked investments.
        /// </summary>
        [HttpPost("goals")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public Task<IActionResult> CreateGoal([FromBody] FinancialGoalCreateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(CreateGoal), new { dto.GoalName, dto.TargetAmount },
                HttpStatusCode.Created, AppMessage.GoalCreateSuccess,
                lp => _wealthService.CreateGoalAsync(lp, dto, cancellationToken));

        /// <summary>
        /// Updates an existing financial goal's target amount, category, target date, or notes.
        /// </summary>
        [HttpPut("goals/{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> UpdateGoal(string id, [FromBody] FinancialGoalUpdateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(UpdateGoal), new { id, dto.GoalName },
                HttpStatusCode.OK, AppMessage.GoalUpdateSuccess,
                lp => _wealthService.UpdateGoalAsync(lp, id, dto, cancellationToken));

        /// <summary>
        /// Closes an achieved financial goal and optionally closes linked investments to remove them from Total Wealth.
        /// </summary>
        [HttpPatch("goals/{id}/close")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> CloseGoal(string id, [FromBody] FinancialGoalCloseDto? dto, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(CloseGoal), new { id, closeLinkedInvestments = dto?.CloseLinkedInvestments ?? true },
                HttpStatusCode.OK, AppMessage.GoalCloseSuccess,
                lp => _wealthService.CloseGoalAsync(lp, id, dto ?? new FinancialGoalCloseDto(), cancellationToken));

        /// <summary>
        /// Deletes a financial goal for the authenticated user.
        /// </summary>
        [HttpDelete("goals/{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> DeleteGoal(string id, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(DeleteGoal), new { id },
                HttpStatusCode.OK, AppMessage.GoalDeleteSuccess,
                lp => _wealthService.DeleteGoalAsync(lp, id, cancellationToken), includeData: false);

        /// <summary>
        /// Returns default and custom user-created financial goal categories.
        /// </summary>
        [HttpGet("goal-categories")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public Task<IActionResult> GetGoalCategories(CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(GetGoalCategories), null,
                HttpStatusCode.OK, AppMessage.GoalCategoriesFetchSuccess,
                lp => _wealthService.GetGoalCategoriesAsync(lp, cancellationToken));

        /// <summary>
        /// Creates a new custom financial goal category for the authenticated user.
        /// </summary>
        [HttpPost("goal-categories")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public Task<IActionResult> CreateGoalCategory([FromBody] GoalCategoryCreateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(CreateGoalCategory), new { dto.Name },
                HttpStatusCode.Created, AppMessage.GoalCategoryCreateSuccess,
                lp => _wealthService.CreateGoalCategoryAsync(lp, dto, cancellationToken));

        /// <summary>
        /// Deletes a custom financial goal category (default categories cannot be deleted).
        /// </summary>
        [HttpDelete("goal-categories/{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> DeleteGoalCategory(string id, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(DeleteGoalCategory), new { id },
                HttpStatusCode.OK, AppMessage.GoalCategoryDeleteSuccess,
                lp => _wealthService.DeleteGoalCategoryAsync(lp, id, cancellationToken), includeData: false);

        /// <summary>
        /// Returns chronological Buy/SIP/Dividend/Redemption transactions for a specific investment.
        /// </summary>
        [HttpGet("investments/{investmentId}/transactions")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public Task<IActionResult> GetInvestmentTransactions(string investmentId, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(GetInvestmentTransactions), new { investmentId },
                HttpStatusCode.OK, AppMessage.InvestmentTransactionsFetchSuccess,
                lp => _wealthService.GetInvestmentTransactionsAsync(lp, investmentId, cancellationToken));

        /// <summary>
        /// Records a Buy, SIP, Dividend, or Redemption transaction for an investment and updates XIRR/valuation.
        /// </summary>
        [HttpPost("investments/transactions")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> RecordInvestmentTransaction([FromBody] InvestmentTransactionCreateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(RecordInvestmentTransaction), new { dto.InvestmentId, dto.TransactionType, dto.Amount },
                HttpStatusCode.Created, AppMessage.InvestmentTransactionRecordSuccess,
                lp => _wealthService.RecordInvestmentTransactionAsync(lp, dto, cancellationToken));
    }
}
