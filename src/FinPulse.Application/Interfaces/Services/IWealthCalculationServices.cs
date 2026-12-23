using FinPulse.Application.DTOs.ResponseDto;
using FinPulse.Domain.Entities;
using FinPulse.Domain.Enums;

namespace FinPulse.Application.Interfaces.Services
{
    public interface ILoanCalculationService
    {
        decimal CalculateRemainingBalance(decimal totalPayable, decimal totalRepaid);
        decimal CalculateRepaymentProgress(decimal totalPayable, decimal totalRepaid);
        (decimal MonthlyEmi, decimal TotalPayable, decimal TotalInterest, int? EstimatedTenureMonths) CalculateLoanSummary(
            decimal principal,
            LoanInterestType interestType,
            decimal? annualRatePercent,
            int? tenureMonths,
            decimal? monthlyEmi,
            decimal? customTotalPayable = null);
        (decimal PrincipalComponent, decimal InterestComponent) SplitRepayment(
            Loan loan,
            decimal amount,
            LoanPaymentType paymentType);
        DebtPayoffPlanDto CalculatePayoffPlan(IReadOnlyCollection<Loan> activeLoans, decimal extraMonthlyPayment, string strategy);
    }

    public interface IInvestmentCalculationService
    {
        InvestmentResponseDto EnrichInvestment(Investment investment, string? linkedGoalName = null, IReadOnlyCollection<InvestmentTransaction>? transactions = null);
        decimal CalculateFixedDepositMaturity(decimal principal, decimal annualRatePercent, int tenureMonths);
        decimal CalculateRecurringDepositMaturity(decimal monthlyInstallment, decimal annualRatePercent, int tenureMonths);
        decimal? CalculateXirr(IReadOnlyCollection<InvestmentTransaction> transactions, decimal currentValue, DateTime asOfUtc);
        string GetAssetClass(AssetType assetType);
    }

    public interface IGoalCalculationService
    {
        FinancialGoalResponseDto CalculateGoalProgress(FinancialGoal goal, IReadOnlyCollection<InvestmentResponseDto> linkedInvestments);
    }

    public interface INetWorthCalculationService
    {
        (decimal TotalAssets, decimal VerifiedAssets, decimal EstimatedAssets, decimal TotalLiabilities, decimal NetWorth)
            CalculateNetWorth(
                IReadOnlyCollection<InvestmentResponseDto> investments,
                IReadOnlyCollection<LoanResponseDto> loans,
                decimal creditCardOutstanding);

        decimal CalculateEmergencyRunwayMonths(IReadOnlyCollection<InvestmentResponseDto> investments, decimal monthlyExpenses);
    }
}
