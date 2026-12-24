using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.Interfaces.Repositories;
using FinPulse.Application.Services.Calculations;
using FinPulse.Domain.Entities;
using FinPulse.Domain.Enums;

namespace FinPulse.Api.Services
{
    /// <summary>
    /// Hangfire-scheduled service that records due Auto-SIP/RD installments (idempotently)
    /// and syncs AMFI Mutual Fund NAVs when active MutualFund investments have an ExternalSymbol.
    /// </summary>
    public class WealthAutomationService
    {
        private const string AmfiNavFeedUrl = "https://www.amfiindia.com/spages/NAVAll.txt";
        private const string AmfiCacheKey = "amfi_nav_map";

        private readonly IInvestmentRepository _invRepo;
        private readonly IInvestmentTransactionRepository _txRepo;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IMemoryCache _cache;
        private readonly ILogger<WealthAutomationService> _logger;

        public WealthAutomationService(
            IInvestmentRepository invRepo,
            IInvestmentTransactionRepository txRepo,
            IHttpClientFactory httpClientFactory,
            IMemoryCache cache,
            ILogger<WealthAutomationService> logger)
        {
            _invRepo = invRepo;
            _txRepo = txRepo;
            _httpClientFactory = httpClientFactory;
            _cache = cache;
            _logger = logger;
        }

        public async Task RunCycleAsync(CancellationToken cancellationToken = default)
        {
            var candidates = await _invRepo.GetActiveInvestmentsForAutomationAsync(cancellationToken);
            if (candidates.Count == 0) return;

            var lp = new LoggingProperties { CorrelationId = Guid.NewGuid(), EndPoint = "Hangfire:WealthAutomation" };
            var utcNow = DateTime.UtcNow;

            // Batch-load investment transactions once per distinct user (avoids N+1 queries)
            var txByInvestment = new Dictionary<string, List<InvestmentTransaction>>();
            var userIds = candidates.Select(c => c.UserId).Distinct().ToList();
            foreach (var uid in userIds)
            {
                var userTxs = await _txRepo.GetAllByUserIdAsync(lp, uid, cancellationToken);
                foreach (var tx in userTxs)
                {
                    if (!txByInvestment.TryGetValue(tx.InvestmentId, out var list))
                    {
                        list = new List<InvestmentTransaction>();
                        txByInvestment[tx.InvestmentId] = list;
                    }
                    list.Add(tx);
                }
            }

            // 1. Auto-Record Monthly SIP / RD Installments
            var autoInvs = candidates.Where(c => c.AutoRecordMonthly).ToList();
            if (autoInvs.Count > 0)
            {
                var existingTxs = autoInvs
                    .SelectMany(i => txByInvestment.TryGetValue(i.Id, out var list) ? list : Enumerable.Empty<InvestmentTransaction>())
                    .ToList();

                var due = AutoSipPlanner.BuildDueInstallments(autoInvs, existingTxs, utcNow);
                foreach (var tx in due)
                {
                    try
                    {
                        await _txRepo.CreateAsync(lp, tx, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogDebug(ex, "Skipping duplicate/failed auto-SIP insert for {InvestmentId}", tx.InvestmentId);
                    }
                }
            }

            // 2. Live AMFI NAV Sync (only if at least 1 MutualFund has ExternalSymbol)
            var mfCandidates = candidates
                .Where(c => c.AssetType == AssetType.MutualFund && !string.IsNullOrWhiteSpace(c.ExternalSymbol))
                .ToList();

            if (mfCandidates.Count == 0) return;

            var navMap = await GetOrFetchAmfiNavMapAsync(cancellationToken);
            if (navMap.Count == 0) return;

            foreach (var mf in mfCandidates)
            {
                try
                {
                    var code = mf.ExternalSymbol!.Trim();
                    if (!navMap.TryGetValue(code, out var nav) || nav <= 0m) continue;

                    var txs = txByInvestment.TryGetValue(mf.Id, out var list) ? list : new List<InvestmentTransaction>();
                    var totalUnits = txs
                        .Where(t => t.Units.HasValue && t.Units.Value > 0m)
                        .Sum(t => t.TransactionType == InvestmentTransactionType.Redemption ? -t.Units!.Value : t.Units!.Value);

                    if (totalUnits <= 0m) continue;

                    mf.CurrentValue = decimal.Round(totalUnits * nav, 2, MidpointRounding.AwayFromZero);
                    mf.ExternalProvider = "AMFI";
                    mf.LastSyncedAt = utcNow;
                    mf.ModifiedBy = "system-amfi-sync";
                    mf.ModifiedOn = utcNow;
                    await _invRepo.UpdateInvestmentAsync(lp, mf, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to sync AMFI NAV for investment {InvestmentId}", mf.Id);
                }
            }
        }

        private async Task<Dictionary<string, decimal>> GetOrFetchAmfiNavMapAsync(CancellationToken cancellationToken)
        {
            if (_cache.TryGetValue(AmfiCacheKey, out Dictionary<string, decimal>? cached) && cached != null)
                return cached;

            var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(10);
            var raw = await client.GetStringAsync(AmfiNavFeedUrl, cancellationToken);
            var parsed = AmfiNavParser.ParseNavFeed(raw);
            if (parsed.Count > 0)
            {
                _cache.Set(AmfiCacheKey, parsed, TimeSpan.FromHours(12));
            }
            return parsed;
        }
    }
}
