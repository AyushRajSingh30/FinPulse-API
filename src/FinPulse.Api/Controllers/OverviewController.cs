using System.Net;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using FinPulse.Api.Authorization.Attributes;
using FinPulse.Application.Interfaces.Services;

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

        [HttpGet("dashboard")]
        public Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(GetDashboard), null, HttpStatusCode.OK, "Overview dashboard fetched successfully.",
                lp => _overviewService.GetOverviewDashboardAsync(lp, cancellationToken));

        [HttpPost("snapshots/capture")]
        public Task<IActionResult> CaptureSnapshot(CancellationToken cancellationToken)
            => ExecuteAsync(_logger, nameof(CaptureSnapshot), null, HttpStatusCode.Created, "Net worth snapshot captured successfully.",
                lp => _overviewService.CaptureNetWorthSnapshotAsync(lp, cancellationToken));
    }
}
