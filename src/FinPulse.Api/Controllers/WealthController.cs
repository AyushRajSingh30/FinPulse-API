using System.Net;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using FinPulse.Api.Authorization.Attributes;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.Interfaces.Services;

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

        [HttpGet("dashboard")]
        public Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(GetDashboard), null, HttpStatusCode.OK, "Wealth dashboard fetched successfully.",
                lp => _wealthService.GetWealthDashboardAsync(lp, cancellationToken));

        [HttpPost("investments")]
        public Task<IActionResult> CreateInvestment([FromBody] InvestmentCreateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(CreateInvestment), new { dto.InvestmentName, dto.AssetType },
                HttpStatusCode.Created, "Investment created successfully.",
                lp => _wealthService.CreateInvestmentAsync(lp, dto, cancellationToken));

        [HttpPut("investments/{id}")]
        public Task<IActionResult> UpdateInvestment(string id, [FromBody] InvestmentUpdateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(UpdateInvestment), new { id, dto.InvestmentName },
                HttpStatusCode.OK, "Investment updated successfully.",
                lp => _wealthService.UpdateInvestmentAsync(lp, id, dto, cancellationToken));

        [HttpDelete("investments/{id}")]
        public Task<IActionResult> DeleteInvestment(string id, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(DeleteInvestment), new { id },
                HttpStatusCode.OK, "Investment deleted successfully.",
                lp => _wealthService.DeleteInvestmentAsync(lp, id, cancellationToken), includeData: false);

        [HttpPost("goals")]
        public Task<IActionResult> CreateGoal([FromBody] FinancialGoalCreateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(CreateGoal), new { dto.GoalName, dto.TargetAmount },
                HttpStatusCode.Created, "Financial goal created successfully.",
                lp => _wealthService.CreateGoalAsync(lp, dto, cancellationToken));

        [HttpPut("goals/{id}")]
        public Task<IActionResult> UpdateGoal(string id, [FromBody] FinancialGoalUpdateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(UpdateGoal), new { id, dto.GoalName },
                HttpStatusCode.OK, "Financial goal updated successfully.",
                lp => _wealthService.UpdateGoalAsync(lp, id, dto, cancellationToken));

        [HttpDelete("goals/{id}")]
        public Task<IActionResult> DeleteGoal(string id, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(DeleteGoal), new { id },
                HttpStatusCode.OK, "Financial goal deleted successfully.",
                lp => _wealthService.DeleteGoalAsync(lp, id, cancellationToken), includeData: false);

        [HttpGet("goal-categories")]
        public Task<IActionResult> GetGoalCategories(CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(GetGoalCategories), null,
                HttpStatusCode.OK, "Goal categories fetched successfully.",
                lp => _wealthService.GetGoalCategoriesAsync(lp, cancellationToken));

        [HttpPost("goal-categories")]
        public Task<IActionResult> CreateGoalCategory([FromBody] GoalCategoryCreateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(CreateGoalCategory), new { dto.Name },
                HttpStatusCode.Created, "Goal category created successfully.",
                lp => _wealthService.CreateGoalCategoryAsync(lp, dto, cancellationToken));

        [HttpDelete("goal-categories/{id}")]
        public Task<IActionResult> DeleteGoalCategory(string id, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(DeleteGoalCategory), new { id },
                HttpStatusCode.OK, "Goal category deleted successfully.",
                lp => _wealthService.DeleteGoalCategoryAsync(lp, id, cancellationToken), includeData: false);

        [HttpGet("investments/{investmentId}/transactions")]
        public Task<IActionResult> GetInvestmentTransactions(string investmentId, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(GetInvestmentTransactions), new { investmentId },
                HttpStatusCode.OK, "Investment transactions fetched successfully.",
                lp => _wealthService.GetInvestmentTransactionsAsync(lp, investmentId, cancellationToken));

        [HttpPost("investments/transactions")]
        public Task<IActionResult> RecordInvestmentTransaction([FromBody] InvestmentTransactionCreateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(RecordInvestmentTransaction), new { dto.InvestmentId, dto.TransactionType, dto.Amount },
                HttpStatusCode.Created, "Investment transaction recorded successfully.",
                lp => _wealthService.RecordInvestmentTransactionAsync(lp, dto, cancellationToken));
    }
}
