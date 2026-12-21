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
    public class LoansController : BaseController
    {
        private readonly ILoanService _loanService;
        private readonly ILogger _logger;

        public LoansController(ILoggerProvider loggerHelper, ILoanService loanService)
        {
            _loanService = loanService;
            _logger = loggerHelper.GetLogger<LoansController>();
        }

        /// <summary>
        /// Returns all loans, credit card outstanding summary, lender breakdown, and category distribution.
        /// </summary>
        [HttpGet("dashboard")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(GetDashboard), null, HttpStatusCode.OK, AppMessage.LoanDashboardFetchSuccess,
                lp => _loanService.GetLoanDashboardAsync(lp, cancellationToken));

        /// <summary>
        /// Registers a new loan and generates an automatic loan code.
        /// </summary>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public Task<IActionResult> CreateLoan([FromBody] LoanCreateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(CreateLoan), new { dto.LoanName, dto.Lender, dto.OriginalPrincipal },
                HttpStatusCode.Created, AppMessage.LoanCreateSuccess,
                lp => _loanService.CreateLoanAsync(lp, dto, cancellationToken));

        /// <summary>
        /// Updates editable details of an existing loan (name, lender, category, interest rate, EMI, due date, notes).
        /// </summary>
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> UpdateLoan(string id, [FromBody] LoanUpdateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(UpdateLoan), new { id, dto.LoanName },
                HttpStatusCode.OK, AppMessage.LoanUpdateSuccess,
                lp => _loanService.UpdateLoanAsync(lp, id, dto, cancellationToken));

        /// <summary>
        /// Marks an active loan as Closed while preserving its full transaction history.
        /// </summary>
        [HttpPatch("{id}/close")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> CloseLoan(string id, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(CloseLoan), new { id },
                HttpStatusCode.OK, AppMessage.LoanCloseSuccess,
                lp => _loanService.CloseLoanAsync(lp, id, cancellationToken));

        /// <summary>
        /// Reopens a previously closed loan back to Active status.
        /// </summary>
        [HttpPatch("{id}/reopen")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> ReopenLoan(string id, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(ReopenLoan), new { id },
                HttpStatusCode.OK, AppMessage.LoanReopenSuccess,
                lp => _loanService.ReopenLoanAsync(lp, id, cancellationToken));

        /// <summary>
        /// Deletes a loan and its associated transaction ledger entries.
        /// </summary>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> DeleteLoan(string id, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(DeleteLoan), new { id },
                HttpStatusCode.OK, AppMessage.LoanDeleteSuccess,
                lp => _loanService.DeleteLoanAsync(lp, id, cancellationToken), includeData: false);

        /// <summary>
        /// Returns chronological borrowing and repayment transactions for a specific loan.
        /// </summary>
        [HttpGet("{loanId}/transactions")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public Task<IActionResult> GetLoanTransactions(string loanId, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(GetLoanTransactions), new { loanId },
                HttpStatusCode.OK, AppMessage.LoanTransactionsFetchSuccess,
                lp => _loanService.GetLoanTransactionsAsync(lp, loanId, cancellationToken));

        /// <summary>
        /// Returns all loan transactions across all loans for the authenticated user.
        /// </summary>
        [HttpGet("transactions")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public Task<IActionResult> GetAllLoanTransactions(CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(GetAllLoanTransactions), null,
                HttpStatusCode.OK, AppMessage.AllLoanTransactionsFetchSuccess,
                lp => _loanService.GetAllLoanTransactionsAsync(lp, cancellationToken));

        /// <summary>
        /// Records a loan borrowing or repayment transaction and recalculates the remaining balance.
        /// </summary>
        [HttpPost("transactions")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> RecordLoanTransaction([FromBody] LoanTransactionCreateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(RecordLoanTransaction), new { dto.LoanId, dto.TransactionType, dto.Amount },
                HttpStatusCode.Created, AppMessage.LoanTransactionRecordSuccess,
                lp => _loanService.RecordLoanTransactionAsync(lp, dto, cancellationToken));

        /// <summary>
        /// Simulates an Avalanche (highest interest) or Snowball (smallest balance) debt payoff schedule.
        /// </summary>
        [HttpGet("payoff-plan")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public Task<IActionResult> GetPayoffPlan([FromQuery] decimal extraMonthly = 0m, [FromQuery] string strategy = "Avalanche", CancellationToken cancellationToken = default)
            => ExecuteAsync(_logger, nameof(GetPayoffPlan), new { extraMonthly, strategy },
                HttpStatusCode.OK, AppMessage.DebtPayoffPlanSuccess,
                lp => _loanService.GetDebtPayoffPlanAsync(lp, extraMonthly, strategy, cancellationToken));
    }
}
