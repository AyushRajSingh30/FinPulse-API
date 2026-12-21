using System.Net;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using FinPulse.Api.Authorization.Attributes;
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
    public class OverviewController : BaseController
    {
        private readonly IOverviewService _overviewService;
        private readonly ILogger _logger;

        public OverviewController(ILoggerProvider loggerHelper, IOverviewService overviewService)
        {
            _overviewService = overviewService;
            _logger = loggerHelper.GetLogger<OverviewController>();
        }

        /// <summary>
        /// Returns the executive Net Worth, monthly cashflow, loan/maturity schedules, and goal progress.
        /// </summary>
        [HttpGet("dashboard")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(GetDashboard), null, HttpStatusCode.OK, AppMessage.OverviewDashboardFetchSuccess,
                lp => _overviewService.GetOverviewDashboardAsync(lp, cancellationToken));

        /// <summary>
        /// Captures or refreshes the current month's Net Worth snapshot for historical trend tracking.
        /// </summary>
        [HttpPost("snapshots/capture")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public Task<IActionResult> CaptureSnapshot(CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(CaptureSnapshot), null, HttpStatusCode.Created, AppMessage.NetWorthSnapshotCaptureSuccess,
                lp => _overviewService.CaptureNetWorthSnapshotAsync(lp, cancellationToken));
    }
}
