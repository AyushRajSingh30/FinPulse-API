using FinPulse.Application.DTOs.ResponseDto;
using FinPulse.Application.Services.Calculations;
using FinPulse.Domain.Entities;
using FinPulse.Domain.Enums;
using Xunit;

namespace FinPulse.Application.Tests.Services
{
    public class WealthCalculationServiceTests
    {
        [Fact]
        public void LoanCalculationService_CalculatesRemainingAndProgress()
        {
            var svc = new LoanCalculationService();

            Assert.Equal(35000m, svc.CalculateRemainingBalance(100000m, 65000m));
            Assert.Equal(0m, svc.CalculateRemainingBalance(50000m, 60000m));
            Assert.Equal(65m, svc.CalculateRepaymentProgress(100000m, 65000m));
        }

        [Fact]
        public void InvestmentCalculationService_FixedDepositQuarterlyCompounding_IsAccurate()
        {
            var svc = new InvestmentCalculationService();
            // P = 100000, r = 8% p.a., t = 12 months => 100000 * (1 + 0.02)^4 = 108243.22
            var maturity = svc.CalculateFixedDepositMaturity(100000m, 8m, 12);

            Assert.Equal(108243.22m, maturity);
        }

        [Fact]
        public void InvestmentCalculationService_RecurringDeposit_ReturnsGreaterThanInvested()
        {
            var svc = new InvestmentCalculationService();
            var maturity = svc.CalculateRecurringDepositMaturity(5000m, 7.5m, 12);

            Assert.True(maturity > 60000m);
        }

        [Fact]
        public void GoalCalculationService_ComputesFundedPercentageAndStatus()
        {
            var svc = new GoalCalculationService();
            var goal = new FinancialGoal
            {
                Id = "g1",
                GoalName = "Emergency Fund",
                TargetAmount = 300000m
            };
            var linked = new List<InvestmentResponseDto>
            {
                new() { Id = "i1", TotalInvested = 150000m, CurrentValue = 165000m, ProjectedMaturityValue = 180000m, Status = InvestmentStatus.Active }
            };

            var result = svc.CalculateGoalProgress(goal, linked);

            Assert.Equal(55m, result.PercentageFunded);
            Assert.Equal(135000m, result.RemainingGap);
            Assert.Equal(GoalStatus.InProgress, result.Status);
        }

        [Fact]
        public void GoalCalculationService_ClosedGoal_PreservesClosedLinkedInvestmentsAndStatus()
        {
            var svc = new GoalCalculationService();
            var goal = new FinancialGoal
            {
                Id = "g1",
                GoalName = "Buy Mobile",
                TargetAmount = 50000m,
                IsClosed = true,
                ClosedOn = DateTime.UtcNow,
                AchievedAmount = 50000m
            };
            var linked = new List<InvestmentResponseDto>
            {
                new() { Id = "i1", TotalInvested = 50000m, CurrentValue = 50000m, ProjectedMaturityValue = 50000m, Status = InvestmentStatus.Closed }
            };

            var result = svc.CalculateGoalProgress(goal, linked);

            Assert.True(result.IsClosed);
            Assert.Equal(GoalStatus.Closed, result.Status);
            Assert.Equal(50000m, result.CurrentValuation);
            Assert.Equal(100m, result.PercentageFunded);
            Assert.Equal(0m, result.RemainingGap);
            Assert.Single(result.LinkedInvestmentIds);
        }

        [Fact]
        public void NetWorthCalculationService_SeparatesVerifiedAndEstimatedAndSubtractsLiabilities()
        {
            var svc = new NetWorthCalculationService();
            var investments = new List<InvestmentResponseDto>
            {
                new() { CurrentValue = 200000m, IsVerifiedBalance = true, Status = InvestmentStatus.Active },
                new() { CurrentValue = 150000m, IsVerifiedBalance = false, Status = InvestmentStatus.Active }
            };
            var loans = new List<LoanResponseDto>
            {
                new() { RemainingBalance = 80000m, Status = LoanStatus.Active }
            };

            var (totalAssets, verified, estimated, totalLiab, netWorth) = svc.CalculateNetWorth(investments, loans, 10000m);

            Assert.Equal(350000m, totalAssets);
            Assert.Equal(200000m, verified);
            Assert.Equal(150000m, estimated);
            Assert.Equal(90000m, totalLiab);
            Assert.Equal(260000m, netWorth);
        }

        [Fact]
        public void InvestmentCalculationService_CalculatesXirrAndAssetClass()
        {
            var svc = new InvestmentCalculationService();
            var txs = new List<InvestmentTransaction>
            {
                new() { TransactionDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc), TransactionType = InvestmentTransactionType.Buy, Amount = 100000m }
            };
            var xirr = svc.CalculateXirr(txs, 112000m, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

            Assert.NotNull(xirr);
            Assert.InRange(xirr!.Value, 11.5m, 12.5m);
            Assert.Equal("Equity", svc.GetAssetClass(AssetType.MutualFund));
            Assert.Equal("Fixed Income", svc.GetAssetClass(AssetType.FixedDeposit));
        }

        [Fact]
        public void LoanCalculationService_PayoffPlan_OrdersByAvalanche()
        {
            var svc = new LoanCalculationService();
            var loans = new List<Loan>
            {
                new() { Id = "l1", LoanName = "Family Loan", Lender = "Baba", RemainingBalance = 50000m, InterestRate = 0m, MonthlyEmi = 5000m, Status = LoanStatus.Active },
                new() { Id = "l2", LoanName = "Bike Loan", Lender = "HDFC", RemainingBalance = 80000m, InterestRate = 10m, MonthlyEmi = 8000m, Status = LoanStatus.Active }
            };

            var plan = svc.CalculatePayoffPlan(loans, 2000m, "Avalanche");

            Assert.Equal("Avalanche", plan.Strategy);
            Assert.Equal("l2", plan.PayoffOrder[0].LoanId); // Higher interest rate prioritized first
            Assert.True(plan.TotalMonthsToDebtFree > 0);
        }

        [Fact]
        public void LoanCalculationService_ReducingFixedWithEmi_ComputesTotalPayableAndAllowsOverride()
        {
            var svc = new LoanCalculationService();

            var auto = svc.CalculateLoanSummary(100000m, LoanInterestType.ReducingFixed, 12m, null, 10000m);
            Assert.True(auto.TotalPayable > 100000m);
            Assert.True(auto.EstimatedTenureMonths >= 10);

            var custom = svc.CalculateLoanSummary(100000m, LoanInterestType.Flat, 10m, 12, null, 108500m);
            Assert.Equal(108500m, custom.TotalPayable);
            Assert.Equal(8500m, custom.TotalInterest);
        }
    }
}
