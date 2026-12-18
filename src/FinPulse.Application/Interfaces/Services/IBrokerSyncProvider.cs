using FinPulse.Domain.Enums;

namespace FinPulse.Application.Interfaces.Services
{
    public class NormalizedBrokerHoldingDto
    {
        public string ProviderName { get; set; } = string.Empty;
        public string ExternalSymbol { get; set; } = string.Empty;
        public string InvestmentName { get; set; } = string.Empty;
        public AssetType AssetType { get; set; } = AssetType.StocksETF;
        public decimal TotalInvested { get; set; }
        public decimal CurrentValue { get; set; }
        public DateTime SyncedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Extensible adapter contract for external broker integrations (e.g., Zerodha, Groww).
    /// Each broker maps its proprietary API response into NormalizedBrokerHoldingDto
    /// without requiring changes to core WealthService, UI, or Excel exports.
    /// </summary>
    public interface IBrokerSyncProvider
    {
        string ProviderName { get; }
        Task<List<NormalizedBrokerHoldingDto>> FetchHoldingsAsync(string userId, string accessToken, CancellationToken cancellationToken = default);
    }
}
