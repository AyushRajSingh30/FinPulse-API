using FinPulse.Domain.Enums;

namespace FinPulse.Application.DTOs.ResponseDto
{
    public class LoanResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string LoanCode { get; set; } = string.Empty;
        public string LoanName { get; set; } = string.Empty;
        public string Lender { get; set; } = string.Empty;
        public LoanCategory Category { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public decimal OpeningBalance { get; set; }
        public decimal TotalBorrowed { get; set; }
        public decimal TotalPayable { get; set; }
        public decimal TotalInterest { get; set; }
        public decimal TotalRepaid { get; set; }
        public decimal RemainingBalance { get; set; }
        public decimal RemainingPrincipal { get; set; }
        public decimal TotalInterestPaid { get; set; }
        public decimal WaivedAmount { get; set; }
        public decimal RepaymentProgressPercentage { get; set; }
        public LoanInterestType InterestType { get; set; }
        public int? TenureMonths { get; set; }
        public bool IsCustomTotalPayable { get; set; }
        public decimal? InterestRate { get; set; }
        public decimal? MonthlyEmi { get; set; }
        public DateTime? DueDate { get; set; }
        public LoanStatus Status { get; set; }
        public string? Notes { get; set; }
    }

    public class LoanTransactionResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string LoanId { get; set; } = string.Empty;
        public string TransactionCode { get; set; } = string.Empty;
        public DateTime TransactionDate { get; set; }
        public string Description { get; set; } = string.Empty;
        public LoanTransactionType TransactionType { get; set; }
        public LoanPaymentType PaymentType { get; set; }
        public decimal Amount { get; set; }
        public decimal PrincipalComponent { get; set; }
        public decimal InterestComponent { get; set; }
        public PaymentMethod PaymentMode { get; set; }
        public string? Notes { get; set; }
    }

    public class LoanDashboardDto
    {
        public decimal OpeningBalance { get; set; }
        public decimal TotalBorrowed { get; set; }
        public decimal TotalRepaid { get; set; }
        public decimal TotalOutstanding { get; set; }
        public decimal CreditCardOutstanding { get; set; }
        public int ActiveLoansCount { get; set; }
        public int ClosedLoansCount { get; set; }
        public List<LoanResponseDto> Loans { get; set; } = new();
        public List<LenderBreakdownItem> LenderBreakdown { get; set; } = new();
        public List<LoanCategoryBreakdownItem> CategoryBreakdown { get; set; } = new();
    }

    public class LenderBreakdownItem
    {
        public string Lender { get; set; } = string.Empty;
        public decimal TotalBorrowed { get; set; }
        public decimal TotalRepaid { get; set; }
        public decimal Outstanding { get; set; }
    }

    public class LoanCategoryBreakdownItem
    {
        public string Category { get; set; } = string.Empty;
        public decimal Outstanding { get; set; }
        public int Count { get; set; }
    }

    public class InvestmentResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string InvestmentCode { get; set; } = string.Empty;
        public string InvestmentName { get; set; } = string.Empty;
        public string Institution { get; set; } = string.Empty;
        public AssetType AssetType { get; set; }
        public string AssetTypeName { get; set; } = string.Empty;
        public string? LinkedGoalId { get; set; }
        public string? LinkedGoalName { get; set; }
        public DateTime InvestmentDate { get; set; }
        public decimal PrincipalAmount { get; set; }
        public decimal TotalInvested { get; set; }
        public decimal? MonthlyContribution { get; set; }
        public decimal? InterestRate { get; set; }
        public int? TenureMonths { get; set; }
        public int? TenureDays { get; set; }
        public DateTime? MaturityDate { get; set; }
        public decimal CurrentValue { get; set; }
        public decimal ProjectedMaturityValue { get; set; }
        public decimal ExpectedGain { get; set; }
        public decimal ReturnPercentage { get; set; }
        public bool IsVerifiedBalance { get; set; }
        public bool AutoRecordMonthly { get; set; }
        public string CalculationMethod { get; set; } = string.Empty;
        public decimal? XirrPercentage { get; set; }
        public string AssetClass { get; set; } = string.Empty;
        public string ExternalProvider { get; set; } = "Manual";
        public string? ExternalSymbol { get; set; }
        public DateTime? LastSyncedAt { get; set; }
        public InvestmentStatus Status { get; set; }
        public string? Notes { get; set; }
    }

    public class InvestmentTransactionResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string InvestmentId { get; set; } = string.Empty;
        public DateTime TransactionDate { get; set; }
        public InvestmentTransactionType TransactionType { get; set; }
        public decimal Amount { get; set; }
        public decimal? Units { get; set; }
        public string? Notes { get; set; }
    }

    public class NetWorthSnapshotDto
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public string Label { get; set; } = string.Empty;
        public decimal TotalAssets { get; set; }
        public decimal TotalLiabilities { get; set; }
        public decimal NetWorth { get; set; }
    }

    public class LoanPayoffPlanItemDto
    {
        public string LoanId { get; set; } = string.Empty;
        public string LoanName { get; set; } = string.Empty;
        public string Lender { get; set; } = string.Empty;
        public decimal RemainingBalance { get; set; }
        public decimal InterestRate { get; set; }
        public decimal MonthlyEmi { get; set; }
        public int EstimatedMonthsToPayoff { get; set; }
        public decimal EstimatedInterestCost { get; set; }
        public int PriorityOrder { get; set; }
    }

    public class DebtPayoffPlanDto
    {
        public string Strategy { get; set; } = "Avalanche";
        public decimal ExtraMonthlyPayment { get; set; }
        public int TotalMonthsToDebtFree { get; set; }
        public decimal TotalEstimatedInterest { get; set; }
        public List<LoanPayoffPlanItemDto> PayoffOrder { get; set; } = new();
    }

    public class GoalCategoryResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsCustom { get; set; }
    }

    public class FinancialGoalResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string GoalCode { get; set; } = string.Empty;
        public string GoalName { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public decimal TargetAmount { get; set; }
        public decimal? ExpectedInflationPercent { get; set; }
        public decimal InflationAdjustedTargetAmount { get; set; }
        public int MonthsRemaining { get; set; }
        public decimal RequiredMonthlySip { get; set; }
        public DateTime TargetDate { get; set; }
        public decimal CurrentlyInvested { get; set; }
        public decimal CurrentValuation { get; set; }
        public decimal ProjectedValue { get; set; }
        public decimal RemainingGap { get; set; }
        public decimal PercentageFunded { get; set; }
        public GoalStatus Status { get; set; }
        public bool IsClosed { get; set; }
        public DateTime? ClosedOn { get; set; }
        public List<string> LinkedInvestmentIds { get; set; } = new();
        public string? Notes { get; set; }
    }

    public class WealthDashboardDto
    {
        public decimal TotalInvested { get; set; }
        public decimal CurrentPortfolioValue { get; set; }
        public decimal VerifiedAssetsValue { get; set; }
        public decimal EstimatedAssetsValue { get; set; }
        public int ActiveInvestmentsCount { get; set; }
        public decimal ExpectedMaturityValue { get; set; }
        public decimal ExpectedReturns { get; set; }
        public decimal OverallGrowthPercentage { get; set; }
        public List<InvestmentResponseDto> Investments { get; set; } = new();
        public List<FinancialGoalResponseDto> Goals { get; set; } = new();
        public List<AssetAllocationItem> AssetAllocation { get; set; } = new();
    }

    public class AssetAllocationItem
    {
        public string AssetType { get; set; } = string.Empty;
        public decimal Invested { get; set; }
        public decimal CurrentValue { get; set; }
        public decimal Percentage { get; set; }
    }

    public class OverviewDashboardDto
    {
        public decimal TotalAssets { get; set; }
        public decimal VerifiedAssets { get; set; }
        public decimal EstimatedAssets { get; set; }
        public decimal TotalLoanLiabilities { get; set; }
        public decimal CreditCardLiabilities { get; set; }
        public decimal TotalLiabilities { get; set; }
        public decimal NetWorth { get; set; }
        public decimal MonthlyIncome { get; set; }
        public decimal MonthlyExpenses { get; set; }
        public decimal MonthlySavings { get; set; }
        public decimal EmergencyFundRunwayMonths { get; set; }
        public List<NetWorthSnapshotDto> NetWorthHistory { get; set; } = new();
        public List<MonthTrendItem> MonthlyTrend { get; set; } = new();
        public List<AssetAllocationItem> InvestmentAllocation { get; set; } = new();
        public List<LoanResponseDto> UpcomingLoanPayments { get; set; } = new();
        public List<InvestmentResponseDto> UpcomingMaturities { get; set; } = new();
        public List<FinancialGoalResponseDto> GoalProgress { get; set; } = new();
    }
}
