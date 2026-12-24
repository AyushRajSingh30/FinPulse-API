using System.Globalization;
using FinPulse.Domain.Entities;
using FinPulse.Domain.Enums;

namespace FinPulse.Application.Services.Calculations
{
    public static class AutoSipPlanner
    {
        /// <summary>
        /// Generates idempotent monthly SIP/RD installment transactions due on <paramref name="asOfUtc"/>.
        /// Clamps month-end days (29/30/31) and respects TenureMonths and MaturityDate caps.
        /// </summary>
        public static List<InvestmentTransaction> BuildDueInstallments(
            IReadOnlyCollection<Investment> investments,
            IReadOnlyCollection<InvestmentTransaction> existingTransactions,
            DateTime asOfUtc)
        {
            var existingKeys = existingTransactions
                .Where(t => !string.IsNullOrWhiteSpace(t.IdempotencyKey))
                .Select(t => t.IdempotencyKey!)
                .ToHashSet(StringComparer.Ordinal);

            var sipCountByInv = existingTransactions
                .Where(t => t.TransactionType == InvestmentTransactionType.SIP)
                .GroupBy(t => t.InvestmentId)
                .ToDictionary(g => g.Key, g => g.Count());

            var dueTransactions = new List<InvestmentTransaction>();
            var daysInCurrentMonth = DateTime.DaysInMonth(asOfUtc.Year, asOfUtc.Month);

            foreach (var inv in investments)
            {
                if (!inv.AutoRecordMonthly || inv.Status != InvestmentStatus.Active) continue;
                if (inv.AssetType is not (AssetType.RecurringDeposit or AssetType.MutualFund)) continue;

                var monthly = inv.MonthlyContribution ?? 0m;
                if (monthly <= 0m) continue;
                if (inv.InvestmentDate.Date > asOfUtc.Date) continue;
                if (inv.MaturityDate.HasValue && inv.MaturityDate.Value.Date < asOfUtc.Date) continue;

                var dueDay = Math.Min(inv.InvestmentDate.Day, daysInCurrentMonth);
                if (asOfUtc.Day != dueDay) continue;

                var recordedSips = sipCountByInv.TryGetValue(inv.Id, out var c) ? c : 0;
                if (inv.TenureMonths.HasValue && inv.TenureMonths.Value > 0 && recordedSips >= inv.TenureMonths.Value)
                    continue;

                var idempotencyKey = $"{inv.Id}:{asOfUtc:yyyy-MM}";
                if (existingKeys.Contains(idempotencyKey)) continue;

                dueTransactions.Add(new InvestmentTransaction
                {
                    UserId = inv.UserId,
                    InvestmentId = inv.Id,
                    TransactionDate = asOfUtc,
                    TransactionType = InvestmentTransactionType.SIP,
                    Amount = decimal.Round(monthly, 2, MidpointRounding.AwayFromZero),
                    IdempotencyKey = idempotencyKey,
                    Notes = $"Auto-recorded monthly installment ({asOfUtc:MMM yyyy})",
                    CreatedBy = "system-autosip",
                    ModifiedBy = "system-autosip",
                    CreatedOn = asOfUtc,
                    ModifiedOn = asOfUtc
                });
            }

            return dueTransactions;
        }
    }

    public static class AmfiNavParser
    {
        /// <summary>
        /// Parses AMFI NAVAll.txt feed lines into a SchemeCode -> NAV dictionary.
        /// Format: Scheme Code;ISIN Div Payout/Growth;ISIN Div Reinvestment;Scheme Name;Net Asset Value;Date
        /// </summary>
        public static Dictionary<string, decimal> ParseNavFeed(string rawNavAllText)
        {
            var result = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(rawNavAllText)) return result;

            using var reader = new StringReader(rawNavAllText);
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line) || !line.Contains(';')) continue;
                var parts = line.Split(';');
                if (parts.Length < 5) continue;

                var schemeCode = parts[0].Trim();
                if (!int.TryParse(schemeCode, out _)) continue;

                if (decimal.TryParse(parts[4].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var nav) && nav > 0m)
                {
                    result[schemeCode] = nav;
                }
            }

            return result;
        }
    }
}
