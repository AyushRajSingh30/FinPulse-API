using FinPulse.Application.DTOs.ResponseDto;
using FinPulse.Application.Interfaces.Services;
using FinPulse.Domain.Entities;
using FinPulse.Domain.Enums;

namespace FinPulse.Application.Services.Calculations
{
    public class LoanCalculationService : ILoanCalculationService
    {
        public decimal CalculateRemainingBalance(decimal totalPayable, decimal totalRepaid)
            => Math.Max(0m, decimal.Round(totalPayable - totalRepaid, 2, MidpointRounding.AwayFromZero));

        public decimal CalculateRepaymentProgress(decimal totalPayable, decimal totalRepaid)
        {
            if (totalPayable <= 0m) return 0m;
            var pct = (totalRepaid / totalPayable) * 100m;
            return Math.Min(100m, decimal.Round(pct, 2, MidpointRounding.AwayFromZero));
        }

        public (decimal MonthlyEmi, decimal TotalPayable, decimal TotalInterest, int? EstimatedTenureMonths) CalculateLoanSummary(
            decimal principal,
            LoanInterestType interestType,
            decimal? annualRatePercent,
            int? tenureMonths,
            decimal? monthlyEmi,
            decimal? customTotalPayable = null)
        {
            var safePrincipal = Math.Max(0m, decimal.Round(principal, 2, MidpointRounding.AwayFromZero));
            var safeRate = Math.Max(0m, annualRatePercent ?? 0m);
            var safeTenure = tenureMonths.HasValue && tenureMonths.Value > 0 ? tenureMonths.Value : (int?)null;
            var safeEmi = monthlyEmi.HasValue && monthlyEmi.Value > 0m
                ? decimal.Round(monthlyEmi.Value, 2, MidpointRounding.AwayFromZero)
                : (decimal?)null;

            if (safePrincipal <= 0m)
                return (safeEmi ?? 0m, 0m, 0m, safeTenure);

            decimal computedEmi = safeEmi ?? 0m;
            decimal computedTotal = safePrincipal;
            int? estimatedTenure = safeTenure;

            switch (interestType)
            {
                case LoanInterestType.None:
                    computedTotal = safePrincipal;
                    if (!safeEmi.HasValue && safeTenure.HasValue)
                        computedEmi = decimal.Round(safePrincipal / safeTenure.Value, 2, MidpointRounding.AwayFromZero);
                    else if (safeEmi.HasValue && !safeTenure.HasValue && safeEmi.Value > 0m)
                        estimatedTenure = (int)Math.Ceiling(safePrincipal / safeEmi.Value);
                    break;

                case LoanInterestType.Flat:
                    if (safeEmi.HasValue && safeTenure.HasValue)
                    {
                        computedTotal = decimal.Round(safeEmi.Value * safeTenure.Value, 2, MidpointRounding.AwayFromZero);
                    }
                    else if (safeRate > 0m && safeTenure.HasValue)
                    {
                        var flatInterest = safePrincipal * (safeRate / 100m) * (safeTenure.Value / 12m);
                        computedTotal = decimal.Round(safePrincipal + flatInterest, 2, MidpointRounding.AwayFromZero);
                        computedEmi = decimal.Round(computedTotal / safeTenure.Value, 2, MidpointRounding.AwayFromZero);
                    }
                    else if (safeEmi.HasValue && safeRate > 0m)
                    {
                        // Estimate 12-month cycle if tenure omitted
                        var flatInterest = safePrincipal * (safeRate / 100m);
                        computedTotal = decimal.Round(safePrincipal + flatInterest, 2, MidpointRounding.AwayFromZero);
                        estimatedTenure = (int)Math.Ceiling(computedTotal / safeEmi.Value);
                    }
                    break;

                case LoanInterestType.ReducingFixed:
                case LoanInterestType.Floating:
                    var r = (double)(safeRate / 100m) / 12.0;
                    if (r > 0 && safeTenure.HasValue)
                    {
                        var factor = Math.Pow(1.0 + r, safeTenure.Value);
                        var emiDouble = (double)safePrincipal * r * factor / (factor - 1.0);
                        computedEmi = safeEmi ?? decimal.Round((decimal)emiDouble, 2, MidpointRounding.AwayFromZero);
                        computedTotal = decimal.Round(computedEmi * safeTenure.Value, 2, MidpointRounding.AwayFromZero);
                    }
                    else if (r > 0 && safeEmi.HasValue && (double)safeEmi.Value > (double)safePrincipal * r)
                    {
                        // User selected Fixed/Floating and entered EMI: compute tenure & TotalPayable
                        var nDouble = Math.Log((double)safeEmi.Value / ((double)safeEmi.Value - (double)safePrincipal * r)) / Math.Log(1.0 + r);
                        var months = Math.Max(1, (int)Math.Ceiling(nDouble));
                        estimatedTenure = months;

                        // Simulate exact final month so TotalPayable doesn't overcount fractional last EMI
                        var bal = safePrincipal;
                        decimal totalPaid = 0m;
                        for (int m = 0; m < months && bal > 0m; m++)
                        {
                            var interest = decimal.Round(bal * (decimal)r, 2, MidpointRounding.AwayFromZero);
                            var due = bal + interest;
                            var pay = Math.Min(due, safeEmi.Value);
                            bal = Math.Max(0m, due - pay);
                            totalPaid += pay;
                        }
                        computedTotal = decimal.Round(totalPaid, 2, MidpointRounding.AwayFromZero);
                    }
                    else if (safeEmi.HasValue && safeTenure.HasValue)
                    {
                        computedTotal = decimal.Round(safeEmi.Value * safeTenure.Value, 2, MidpointRounding.AwayFromZero);
                    }
                    break;
            }

            if (customTotalPayable.HasValue && customTotalPayable.Value > 0m)
            {
                computedTotal = decimal.Round(customTotalPayable.Value, 2, MidpointRounding.AwayFromZero);
            }

            var totalInterest = Math.Max(0m, decimal.Round(computedTotal - safePrincipal, 2, MidpointRounding.AwayFromZero));
            return (computedEmi, computedTotal, totalInterest, estimatedTenure);
        }

        public (decimal PrincipalComponent, decimal InterestComponent) SplitRepayment(
            Loan loan,
            decimal amount,
            LoanPaymentType paymentType)
        {
            var safeAmount = Math.Max(0m, decimal.Round(amount, 2, MidpointRounding.AwayFromZero));
            var remainingPrincipal = loan.RemainingPrincipal > 0m || loan.TotalRepaid > 0m
                ? loan.RemainingPrincipal
                : loan.TotalBorrowed;

            if (paymentType is LoanPaymentType.Prepayment or LoanPaymentType.Settlement ||
                loan.InterestType == LoanInterestType.None)
            {
                var p = Math.Min(safeAmount, remainingPrincipal);
                var i = Math.Max(0m, decimal.Round(safeAmount - p, 2, MidpointRounding.AwayFromZero));
                return (p, i);
            }

            if (loan.InterestType is LoanInterestType.ReducingFixed or LoanInterestType.Floating)
            {
                var monthlyRate = ((loan.InterestRate ?? 0m) / 100m) / 12m;
                var monthlyInterest = monthlyRate > 0m
                    ? decimal.Round(remainingPrincipal * monthlyRate, 2, MidpointRounding.AwayFromZero)
                    : 0m;
                var interestComp = Math.Min(safeAmount, monthlyInterest);
                var principalComp = Math.Min(remainingPrincipal, decimal.Round(safeAmount - interestComp, 2, MidpointRounding.AwayFromZero));
                return (principalComp, interestComp);
            }

            // Flat rate: split proportionally between principal and interest
            var effectiveTotal = loan.TotalPayable > 0m ? loan.TotalPayable : loan.TotalBorrowed;
            var totalInterest = Math.Max(0m, effectiveTotal - loan.TotalBorrowed);
            if (effectiveTotal > 0m && totalInterest > 0m)
            {
                var interestRatio = totalInterest / effectiveTotal;
                var interestComp = decimal.Round(safeAmount * interestRatio, 2, MidpointRounding.AwayFromZero);
                var principalComp = Math.Min(remainingPrincipal, decimal.Round(safeAmount - interestComp, 2, MidpointRounding.AwayFromZero));
                return (principalComp, interestComp);
            }

            return (Math.Min(safeAmount, remainingPrincipal), 0m);
        }

        public DebtPayoffPlanDto CalculatePayoffPlan(
            IReadOnlyCollection<Loan> activeLoans,
            decimal extraMonthlyPayment,
            string strategy)
        {
            var isSnowball = string.Equals(strategy, "Snowball", StringComparison.OrdinalIgnoreCase);
            var normalizedStrategy = isSnowball ? "Snowball" : "Avalanche";

            var ordered = activeLoans
                .Where(l => l.Status == LoanStatus.Active && l.RemainingBalance > 0m)
                .OrderBy(l => isSnowball ? l.RemainingBalance : -(l.InterestRate ?? 0m))
                .ThenBy(l => l.RemainingBalance)
                .Select((l, idx) => new
                {
                    Loan = l,
                    Priority = idx + 1,
                    BaseEmi = l.MonthlyEmi ?? Math.Max(1000m, decimal.Round(l.RemainingBalance / 12m, 2, MidpointRounding.AwayFromZero)),
                    Rate = l.InterestRate ?? 0m
                })
                .ToList();

            var balances = ordered.ToDictionary(x => x.Loan.Id, x => x.Loan.RemainingBalance);
            var interestTotals = ordered.ToDictionary(x => x.Loan.Id, _ => 0m);
            var monthsPaid = ordered.ToDictionary(x => x.Loan.Id, _ => 0);

            var extra = Math.Max(0m, extraMonthlyPayment);
            int month = 0;

            while (balances.Values.Any(b => b > 0m) && month < 360)
            {
                month++;
                decimal rolloverPool = extra;

                // First accrue interest and collect freed EMIs from already closed loans
                foreach (var entry in ordered)
                {
                    var id = entry.Loan.Id;
                    if (balances[id] <= 0m)
                    {
                        rolloverPool += entry.BaseEmi;
                        continue;
                    }

                    var monthlyRate = (double)(entry.Rate / 100m) / 12.0;
                    var interest = monthlyRate > 0 ? decimal.Round(balances[id] * (decimal)monthlyRate, 2, MidpointRounding.AwayFromZero) : 0m;
                    balances[id] += interest;
                    interestTotals[id] += interest;
                }

                // Pay base EMIs, then apply rolloverPool to the highest-priority remaining loan(s)
                foreach (var entry in ordered)
                {
                    var id = entry.Loan.Id;
                    if (balances[id] <= 0m) continue;

                    var pay = Math.Min(balances[id], entry.BaseEmi);
                    balances[id] -= pay;
                    monthsPaid[id] = month;
                }

                foreach (var entry in ordered)
                {
                    if (rolloverPool <= 0m) break;
                    var id = entry.Loan.Id;
                    if (balances[id] <= 0m) continue;

                    var extraPay = Math.Min(balances[id], rolloverPool);
                    balances[id] -= extraPay;
                    rolloverPool -= extraPay;
                    monthsPaid[id] = month;
                }
            }

            var items = ordered.Select(entry => new LoanPayoffPlanItemDto
            {
                LoanId = entry.Loan.Id,
                LoanName = entry.Loan.LoanName,
                Lender = entry.Loan.Lender,
                RemainingBalance = entry.Loan.RemainingBalance,
                InterestRate = entry.Rate,
                MonthlyEmi = entry.BaseEmi,
                EstimatedMonthsToPayoff = monthsPaid[entry.Loan.Id],
                EstimatedInterestCost = decimal.Round(interestTotals[entry.Loan.Id], 2, MidpointRounding.AwayFromZero),
                PriorityOrder = entry.Priority
            }).ToList();

            return new DebtPayoffPlanDto
            {
                Strategy = normalizedStrategy,
                ExtraMonthlyPayment = decimal.Round(extra, 2, MidpointRounding.AwayFromZero),
                TotalMonthsToDebtFree = items.Count > 0 ? items.Max(i => i.EstimatedMonthsToPayoff) : 0,
                TotalEstimatedInterest = decimal.Round(items.Sum(i => i.EstimatedInterestCost), 2, MidpointRounding.AwayFromZero),
                PayoffOrder = items
            };
        }
    }

    public class InvestmentCalculationService : IInvestmentCalculationService
    {
        public InvestmentResponseDto EnrichInvestment(
            Investment inv,
            string? linkedGoalName = null,
            IReadOnlyCollection<InvestmentTransaction>? transactions = null)
        {
            var rate = inv.InterestRate ?? 0m;
            var tenure = inv.TenureMonths ?? 0;
            var tenureDays = inv.TenureDays ?? 0;
            var monthly = inv.MonthlyContribution ?? 0m;
            var maturityDate = inv.MaturityDate ?? ((tenure > 0 || tenureDays > 0) ? inv.InvestmentDate.AddMonths(tenure).AddDays(tenureDays) : null);

            decimal totalInvested = inv.PrincipalAmount;
            decimal plannedInvested = inv.PrincipalAmount;
            decimal projectedMaturity = inv.CurrentValue;
            decimal? computedCurrentValue = null;
            string calcMethod;

            switch (inv.AssetType)
            {
                case AssetType.FixedDeposit:
                    totalInvested = inv.PrincipalAmount;
                    plannedInvested = totalInvested;
                    if (rate > 0m && (tenure > 0 || tenureDays > 0))
                    {
                        projectedMaturity = tenureDays > 0 && maturityDate.HasValue
                            ? decimal.Round(CompoundToDate(inv.PrincipalAmount, rate, inv.InvestmentDate, maturityDate.Value), 2, MidpointRounding.AwayFromZero)
                            : CalculateFixedDepositMaturity(inv.PrincipalAmount, rate, tenure);
                    }
                    else
                    {
                        projectedMaturity = inv.CurrentValue;
                    }
                    calcMethod = "FD Quarterly Compounding: P * (1 + r/4)^(4*t)";
                    break;

                case AssetType.RecurringDeposit:
                    var asOfUtc = DateTime.UtcNow;
                    var elapsedInstallments = CalculateElapsedRdInstallments(inv.InvestmentDate, tenure, asOfUtc);
                    var rdMaturityDate = inv.MaturityDate ?? (tenure > 0 ? inv.InvestmentDate.AddMonths(tenure) : asOfUtc);

                    if (transactions != null && transactions.Count > 0)
                    {
                        var deposits = transactions
                            .Where(t => t.TransactionType is InvestmentTransactionType.Buy or InvestmentTransactionType.SIP)
                            .ToList();
                        var redemptions = transactions
                            .Where(t => t.TransactionType == InvestmentTransactionType.Redemption)
                            .Sum(t => t.Amount);

                        totalInvested = Math.Max(0m, inv.PrincipalAmount + deposits.Sum(t => t.Amount) - redemptions);

                        var accrued = CompoundToDate(inv.PrincipalAmount, rate, inv.InvestmentDate, asOfUtc)
                            + deposits.Sum(t => CompoundToDate(t.Amount, rate, t.TransactionDate, asOfUtc))
                            - redemptions;
                        computedCurrentValue = Math.Max(0m, decimal.Round(accrued, 2, MidpointRounding.AwayFromZero));

                        var remainingMonths = Math.Max(0, tenure - elapsedInstallments);
                        plannedInvested = totalInvested + (monthly * remainingMonths);

                        var existingAtMaturity = CompoundToDate(inv.PrincipalAmount, rate, inv.InvestmentDate, rdMaturityDate)
                            + deposits.Sum(t => CompoundToDate(t.Amount, rate, t.TransactionDate, rdMaturityDate))
                            - redemptions;
                        var futureInstallmentsAtMaturity = (monthly > 0m && remainingMonths > 0)
                            ? (rate > 0m
                                ? CalculateRecurringDepositMaturity(monthly, rate, remainingMonths)
                                : monthly * remainingMonths)
                            : 0m;

                        projectedMaturity = Math.Max(0m, decimal.Round(existingAtMaturity + futureInstallmentsAtMaturity, 2, MidpointRounding.AwayFromZero));
                        calcMethod = "RD Hybrid Ledger (Per-Deposit Quarterly Compounding)";
                    }
                    else
                    {
                        totalInvested = inv.PrincipalAmount + (monthly * elapsedInstallments);
                        plannedInvested = inv.PrincipalAmount + (monthly * tenure);
                        computedCurrentValue = (monthly > 0m && rate > 0m && elapsedInstallments > 0)
                            ? inv.PrincipalAmount + CalculateRecurringDepositMaturity(monthly, rate, elapsedInstallments)
                            : totalInvested;
                        projectedMaturity = (monthly > 0m && rate > 0m && tenure > 0)
                            ? inv.PrincipalAmount + CalculateRecurringDepositMaturity(monthly, rate, tenure)
                            : plannedInvested;
                        calcMethod = "RD Quarterly Compounding (Estimated Bank Convention)";
                    }
                    break;

                case AssetType.MutualFund:
                case AssetType.StocksETF:
                    totalInvested = inv.PrincipalAmount;
                    plannedInvested = totalInvested;
                    projectedMaturity = (rate > 0m && tenure > 0)
                        ? CalculateFixedDepositMaturity(inv.CurrentValue > 0m ? inv.CurrentValue : inv.PrincipalAmount, rate, tenure)
                        : inv.CurrentValue;
                    calcMethod = "Market Valuation (Projected returns are estimates, not guaranteed)";
                    break;

                case AssetType.PPF:
                case AssetType.EPF:
                case AssetType.Gold:
                case AssetType.BankBalance:
                case AssetType.OtherAsset:
                default:
                    totalInvested = inv.PrincipalAmount;
                    plannedInvested = totalInvested;
                    projectedMaturity = inv.CurrentValue;
                    calcMethod = "Direct / Manual Valuation";
                    break;
            }

            var currentVal = inv.CurrentValue > 0m ? inv.CurrentValue : (computedCurrentValue ?? totalInvested);
            var expectedGain = decimal.Round(projectedMaturity - plannedInvested, 2, MidpointRounding.AwayFromZero);
            var returnPct = totalInvested > 0m
                ? decimal.Round(((currentVal - totalInvested) / totalInvested) * 100m, 2, MidpointRounding.AwayFromZero)
                : 0m;

            var xirr = transactions != null && transactions.Count > 0
                ? CalculateXirr(transactions, currentVal, DateTime.UtcNow)
                : null;

            return new InvestmentResponseDto
            {
                Id = inv.Id,
                InvestmentCode = inv.InvestmentCode,
                InvestmentName = inv.InvestmentName,
                Institution = inv.Institution,
                AssetType = inv.AssetType,
                AssetTypeName = inv.AssetType.ToString(),
                AssetClass = GetAssetClass(inv.AssetType),
                LinkedGoalId = inv.LinkedGoalId,
                LinkedGoalName = linkedGoalName,
                InvestmentDate = inv.InvestmentDate,
                PrincipalAmount = decimal.Round(inv.PrincipalAmount, 2, MidpointRounding.AwayFromZero),
                TotalInvested = decimal.Round(totalInvested, 2, MidpointRounding.AwayFromZero),
                MonthlyContribution = inv.MonthlyContribution,
                InterestRate = inv.InterestRate,
                TenureMonths = inv.TenureMonths,
                TenureDays = inv.TenureDays,
                MaturityDate = maturityDate,
                CurrentValue = decimal.Round(currentVal, 2, MidpointRounding.AwayFromZero),
                ProjectedMaturityValue = decimal.Round(projectedMaturity, 2, MidpointRounding.AwayFromZero),
                ExpectedGain = expectedGain,
                ReturnPercentage = returnPct,
                XirrPercentage = xirr,
                IsVerifiedBalance = inv.IsVerifiedBalance,
                AutoRecordMonthly = inv.AutoRecordMonthly,
                CalculationMethod = calcMethod,
                ExternalProvider = inv.ExternalProvider,
                ExternalSymbol = inv.ExternalSymbol,
                LastSyncedAt = inv.LastSyncedAt,
                Status = inv.Status,
                Notes = inv.Notes
            };
        }

        public string GetAssetClass(AssetType assetType) => assetType switch
        {
            AssetType.MutualFund or AssetType.StocksETF => "Equity",
            AssetType.FixedDeposit or AssetType.RecurringDeposit or AssetType.PPF or AssetType.EPF => "Fixed Income",
            AssetType.Gold => "Gold",
            AssetType.BankBalance => "Liquid Cash",
            _ => "Other"
        };

        public decimal? CalculateXirr(IReadOnlyCollection<InvestmentTransaction> transactions, decimal currentValue, DateTime asOfUtc)
        {
            if (transactions.Count == 0 || currentValue <= 0m) return null;

            var cashflows = new List<(DateTime Date, double Amount)>();
            foreach (var tx in transactions.OrderBy(t => t.TransactionDate))
            {
                var signed = tx.TransactionType is InvestmentTransactionType.Buy or InvestmentTransactionType.SIP
                    ? -(double)tx.Amount
                    : (double)tx.Amount;
                cashflows.Add((tx.TransactionDate, signed));
            }
            cashflows.Add((asOfUtc, (double)currentValue));

            if (!cashflows.Any(c => c.Amount < 0) || !cashflows.Any(c => c.Amount > 0))
                return null;

            var t0 = cashflows[0].Date;
            double rate = 0.1; // initial guess 10%
            for (int iter = 0; iter < 50; iter++)
            {
                double npv = 0;
                double dNpv = 0;
                foreach (var (date, amt) in cashflows)
                {
                    var years = (date - t0).TotalDays / 365.0;
                    var factor = Math.Pow(1.0 + rate, years);
                    if (double.IsNaN(factor) || double.IsInfinity(factor) || factor == 0) return null;
                    npv += amt / factor;
                    dNpv -= years * amt / (factor * (1.0 + rate));
                }

                if (Math.Abs(npv) < 1e-5) break;
                if (Math.Abs(dNpv) < 1e-9) return null;

                var nextRate = rate - (npv / dNpv);
                if (nextRate <= -0.99 || nextRate > 10.0 || double.IsNaN(nextRate)) return null;
                if (Math.Abs(nextRate - rate) < 1e-6)
                {
                    rate = nextRate;
                    break;
                }
                rate = nextRate;
            }

            return decimal.Round((decimal)(rate * 100.0), 2, MidpointRounding.AwayFromZero);
        }

        public decimal CalculateFixedDepositMaturity(decimal principal, decimal annualRatePercent, int tenureMonths)
        {
            if (principal <= 0m || annualRatePercent <= 0m || tenureMonths <= 0)
                return decimal.Round(principal, 2, MidpointRounding.AwayFromZero);

            var r = (double)(annualRatePercent / 100m);
            var t = tenureMonths / 12.0;
            var factor = (decimal)Math.Pow(1.0 + (r / 4.0), 4.0 * t);
            return decimal.Round(principal * factor, 2, MidpointRounding.AwayFromZero);
        }

        public decimal CalculateRecurringDepositMaturity(decimal monthlyInstallment, decimal annualRatePercent, int tenureMonths)
        {
            if (monthlyInstallment <= 0m || tenureMonths <= 0)
                return 0m;

            if (annualRatePercent <= 0m)
                return decimal.Round(monthlyInstallment * tenureMonths, 2, MidpointRounding.AwayFromZero);

            var i = (double)(annualRatePercent / 100m) / 4.0;
            var n = tenureMonths / 3.0;
            var numerator = Math.Pow(1.0 + i, n) - 1.0;
            var denominator = 1.0 - Math.Pow(1.0 + i, -1.0 / 3.0);
            if (denominator <= 0) return decimal.Round(monthlyInstallment * tenureMonths, 2, MidpointRounding.AwayFromZero);

            var maturity = monthlyInstallment * (decimal)(numerator / denominator);
            return decimal.Round(maturity, 2, MidpointRounding.AwayFromZero);
        }

        private static int CalculateElapsedRdInstallments(DateTime investmentDate, int tenureMonths, DateTime asOfUtc)
        {
            if (tenureMonths <= 0 || investmentDate.Date > asOfUtc.Date)
                return 0;

            var monthsDiff = ((asOfUtc.Year - investmentDate.Year) * 12) + asOfUtc.Month - investmentDate.Month;
            if (asOfUtc.Day < investmentDate.Day)
            {
                monthsDiff--;
            }

            var installmentsPaid = Math.Max(0, monthsDiff) + 1;
            return Math.Min(tenureMonths, installmentsPaid);
        }

        private static decimal CompoundToDate(decimal amount, decimal annualRatePercent, DateTime fromUtc, DateTime toUtc)
        {
            if (amount <= 0m) return 0m;
            if (annualRatePercent <= 0m || toUtc <= fromUtc) return amount;

            var days = (toUtc - fromUtc).TotalDays;
            var r = (double)(annualRatePercent / 100m);
            var factor = Math.Pow(1.0 + (r / 4.0), 4.0 * (days / 365.0));
            return amount * (decimal)factor;
        }
    }

    public class GoalCalculationService : IGoalCalculationService
    {
        public FinancialGoalResponseDto CalculateGoalProgress(FinancialGoal goal, IReadOnlyCollection<InvestmentResponseDto> linkedInvestments)
        {
            // Closed goals preserve all linked investments (including Closed ones) so achieved history stays visible,
            // while WealthService excludes Closed investments from Total Wealth.
            var relevantLinked = goal.IsClosed
                ? linkedInvestments.ToList()
                : linkedInvestments.Where(i => i.Status != InvestmentStatus.Closed).ToList();

            var currentlyInvested = relevantLinked.Sum(i => i.TotalInvested);
            var currentValuation = relevantLinked.Sum(i => i.CurrentValue);
            if (goal.IsClosed && currentValuation <= 0m && goal.AchievedAmount.HasValue)
            {
                currentValuation = goal.AchievedAmount.Value;
            }
            var projectedValue = relevantLinked.Sum(i => i.ProjectedMaturityValue);
            var now = DateTime.UtcNow;
            var rawMonths = ((goal.TargetDate.Year - now.Year) * 12) + goal.TargetDate.Month - now.Month;
            var monthsRemaining = goal.IsClosed ? 0 : Math.Max(1, rawMonths);
            var inflationRate = goal.ExpectedInflationPercent ?? 0m;
            var inflationAdjustedTarget = (!goal.IsClosed && inflationRate > 0m && monthsRemaining > 0)
                ? decimal.Round(goal.TargetAmount * (decimal)Math.Pow(1.0 + (double)(inflationRate / 100m), monthsRemaining / 12.0), 2, MidpointRounding.AwayFromZero)
                : decimal.Round(goal.TargetAmount, 2, MidpointRounding.AwayFromZero);

            var remainingGap = goal.IsClosed
                ? 0m
                : Math.Max(0m, decimal.Round(inflationAdjustedTarget - currentValuation, 2, MidpointRounding.AwayFromZero));
            var pctFunded = inflationAdjustedTarget > 0m
                ? decimal.Round((currentValuation / inflationAdjustedTarget) * 100m, 2, MidpointRounding.AwayFromZero)
                : 0m;

            decimal requiredMonthlySip = 0m;
            if (!goal.IsClosed && remainingGap > 0m && monthsRemaining > 0)
            {
                var weightedRates = relevantLinked.Where(i => (i.InterestRate ?? 0m) > 0m).ToList();
                var avgAnnualRate = weightedRates.Count > 0 ? weightedRates.Average(i => i.InterestRate!.Value) : 0m;
                if (avgAnnualRate > 0m)
                {
                    var monthlyRate = (double)(avgAnnualRate / 1200m);
                    var denom = Math.Pow(1.0 + monthlyRate, monthsRemaining) - 1.0;
                    requiredMonthlySip = denom > 0
                        ? decimal.Round(remainingGap * (decimal)(monthlyRate / denom), 2, MidpointRounding.AwayFromZero)
                        : decimal.Round(remainingGap / monthsRemaining, 2, MidpointRounding.AwayFromZero);
                }
                else
                {
                    requiredMonthlySip = decimal.Round(remainingGap / monthsRemaining, 2, MidpointRounding.AwayFromZero);
                }
            }

            var status = goal.IsClosed
                ? GoalStatus.Closed
                : currentValuation <= 0m
                    ? GoalStatus.NotStarted
                    : currentValuation >= inflationAdjustedTarget
                        ? GoalStatus.Funded
                        : GoalStatus.InProgress;

            return new FinancialGoalResponseDto
            {
                Id = goal.Id,
                GoalCode = goal.GoalCode,
                GoalName = goal.GoalName,
                Category = goal.Category,
                CategoryName = goal.Category,
                TargetAmount = decimal.Round(goal.TargetAmount, 2, MidpointRounding.AwayFromZero),
                ExpectedInflationPercent = goal.ExpectedInflationPercent,
                InflationAdjustedTargetAmount = inflationAdjustedTarget,
                MonthsRemaining = monthsRemaining,
                RequiredMonthlySip = requiredMonthlySip,
                TargetDate = goal.TargetDate,
                CurrentlyInvested = decimal.Round(currentlyInvested, 2, MidpointRounding.AwayFromZero),
                CurrentValuation = decimal.Round(currentValuation, 2, MidpointRounding.AwayFromZero),
                ProjectedValue = decimal.Round(projectedValue, 2, MidpointRounding.AwayFromZero),
                RemainingGap = remainingGap,
                PercentageFunded = pctFunded,
                Status = status,
                IsClosed = goal.IsClosed,
                ClosedOn = goal.ClosedOn,
                LinkedInvestmentIds = relevantLinked.Select(i => i.Id).ToList(),
                Notes = goal.Notes
            };
        }
    }

    public class NetWorthCalculationService : INetWorthCalculationService
    {
        public (decimal TotalAssets, decimal VerifiedAssets, decimal EstimatedAssets, decimal TotalLiabilities, decimal NetWorth)
            CalculateNetWorth(
                IReadOnlyCollection<InvestmentResponseDto> investments,
                IReadOnlyCollection<LoanResponseDto> loans,
                decimal creditCardOutstanding)
        {
            var activeInvestments = investments.Where(i => i.Status != InvestmentStatus.Closed).ToList();
            var verifiedAssets = activeInvestments.Where(i => i.IsVerifiedBalance).Sum(i => i.CurrentValue);
            var estimatedAssets = activeInvestments.Where(i => !i.IsVerifiedBalance).Sum(i => i.CurrentValue);
            var totalAssets = verifiedAssets + estimatedAssets;

            var activeLoanLiability = loans.Where(l => l.Status == LoanStatus.Active).Sum(l => l.RemainingBalance);
            var totalLiabilities = activeLoanLiability + Math.Max(0m, creditCardOutstanding);
            var netWorth = decimal.Round(totalAssets - totalLiabilities, 2, MidpointRounding.AwayFromZero);

            return (
                decimal.Round(totalAssets, 2, MidpointRounding.AwayFromZero),
                decimal.Round(verifiedAssets, 2, MidpointRounding.AwayFromZero),
                decimal.Round(estimatedAssets, 2, MidpointRounding.AwayFromZero),
                decimal.Round(totalLiabilities, 2, MidpointRounding.AwayFromZero),
                netWorth);
        }

        public decimal CalculateEmergencyRunwayMonths(IReadOnlyCollection<InvestmentResponseDto> investments, decimal monthlyExpenses)
        {
            if (monthlyExpenses <= 0m) return 0m;
            var liquidAssets = investments
                .Where(i => i.Status == InvestmentStatus.Active &&
                            (i.AssetType == AssetType.BankBalance ||
                             (i.AssetType == AssetType.FixedDeposit && i.IsVerifiedBalance)))
                .Sum(i => i.CurrentValue);

            return decimal.Round(liquidAssets / monthlyExpenses, 1, MidpointRounding.AwayFromZero);
        }
    }
}
