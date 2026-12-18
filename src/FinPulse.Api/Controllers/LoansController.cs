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
    public class LoansController : BaseController
    {
        private readonly ILoanService _loanService;
        private readonly ILogger _logger;

        public LoansController(ILoggerProvider loggerHelper, ILoanService loanService)
        {
            _loanService = loanService;
            _logger = loggerHelper.GetLogger<LoansController>();
        }

        [HttpGet("dashboard")]
        public Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(GetDashboard), null, HttpStatusCode.OK, "Loan dashboard fetched successfully.",
                lp => _loanService.GetLoanDashboardAsync(lp, cancellationToken));

        [HttpPost]
        public Task<IActionResult> CreateLoan([FromBody] LoanCreateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(CreateLoan), new { dto.LoanName, dto.Lender, dto.OriginalPrincipal },
                HttpStatusCode.Created, "Loan created successfully.",
                lp => _loanService.CreateLoanAsync(lp, dto, cancellationToken));

        [HttpPut("{id}")]
        public Task<IActionResult> UpdateLoan(string id, [FromBody] LoanUpdateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(UpdateLoan), new { id, dto.LoanName },
                HttpStatusCode.OK, "Loan updated successfully.",
                lp => _loanService.UpdateLoanAsync(lp, id, dto, cancellationToken));

        [HttpPatch("{id}/close")]
        public Task<IActionResult> CloseLoan(string id, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(CloseLoan), new { id },
                HttpStatusCode.OK, "Loan closed successfully.",
                lp => _loanService.CloseLoanAsync(lp, id, cancellationToken));

        [HttpPatch("{id}/reopen")]
        public Task<IActionResult> ReopenLoan(string id, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(ReopenLoan), new { id },
                HttpStatusCode.OK, "Loan reopened successfully.",
                lp => _loanService.ReopenLoanAsync(lp, id, cancellationToken));

        [HttpDelete("{id}")]
        public Task<IActionResult> DeleteLoan(string id, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(DeleteLoan), new { id },
                HttpStatusCode.OK, "Loan deleted successfully.",
                lp => _loanService.DeleteLoanAsync(lp, id, cancellationToken), includeData: false);

        [HttpGet("{loanId}/transactions")]
        public Task<IActionResult> GetLoanTransactions(string loanId, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(GetLoanTransactions), new { loanId },
                HttpStatusCode.OK, "Loan transactions fetched successfully.",
                lp => _loanService.GetLoanTransactionsAsync(lp, loanId, cancellationToken));

        [HttpGet("transactions")]
        public Task<IActionResult> GetAllLoanTransactions(CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(GetAllLoanTransactions), null,
                HttpStatusCode.OK, "All loan transactions fetched successfully.",
                lp => _loanService.GetAllLoanTransactionsAsync(lp, cancellationToken));

        [HttpPost("transactions")]
        public Task<IActionResult> RecordLoanTransaction([FromBody] LoanTransactionCreateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(RecordLoanTransaction), new { dto.LoanId, dto.TransactionType, dto.Amount },
                HttpStatusCode.Created, "Loan transaction recorded successfully.",
                lp => _loanService.RecordLoanTransactionAsync(lp, dto, cancellationToken));

        [HttpGet("payoff-plan")]
        public Task<IActionResult> GetPayoffPlan([FromQuery] decimal extraMonthly = 0m, [FromQuery] string strategy = "Avalanche", CancellationToken cancellationToken = default)
            => ExecuteAsync(_logger, nameof(GetPayoffPlan), new { extraMonthly, strategy },
                HttpStatusCode.OK, "Debt payoff plan calculated successfully.",
                lp => _loanService.GetDebtPayoffPlanAsync(lp, extraMonthly, strategy, cancellationToken));
    }
}
