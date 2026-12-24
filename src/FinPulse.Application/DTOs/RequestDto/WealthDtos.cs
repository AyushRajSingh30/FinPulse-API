using System.ComponentModel.DataAnnotations;
using FinPulse.Domain.Enums;

namespace FinPulse.Application.DTOs.RequestDto
{
    public class LoanCreateDto
    {
        [Required, MaxLength(150)]
        public string LoanName { get; set; } = string.Empty;

        [Required, MaxLength(120)]
        public string Lender { get; set; } = string.Empty;

        public LoanCategory Category { get; set; } = LoanCategory.FamilyLoan;
        public DateTime? StartDate { get; set; }

        [Range(0.01, double.MaxValue)]
        public decimal OriginalPrincipal { get; set; }

        public decimal? OpeningBalance { get; set; }
        public LoanInterestType InterestType { get; set; } = LoanInterestType.None;
        public int? TenureMonths { get; set; }
        public decimal? TotalPayable { get; set; }
        public decimal? InterestRate { get; set; }
        public decimal? MonthlyEmi { get; set; }
        public DateTime? DueDate { get; set; }
        public string? Notes { get; set; }
    }

    public class LoanUpdateDto
    {
        [Required, MaxLength(150)]
        public string LoanName { get; set; } = string.Empty;

        [Required, MaxLength(120)]
        public string Lender { get; set; } = string.Empty;

        public LoanCategory Category { get; set; }
        public LoanInterestType InterestType { get; set; } = LoanInterestType.None;
        public int? TenureMonths { get; set; }
        public decimal? TotalPayable { get; set; }
        public decimal? InterestRate { get; set; }
        public decimal? MonthlyEmi { get; set; }
        public DateTime? DueDate { get; set; }
        public string? Notes { get; set; }
    }

    public class LoanTransactionCreateDto
    {
        [Required]
        public string LoanId { get; set; } = string.Empty;

        public DateTime? TransactionDate { get; set; }

        [Required, MaxLength(200)]
        public string Description { get; set; } = string.Empty;

        public LoanTransactionType TransactionType { get; set; } = LoanTransactionType.Repaid;
        public LoanPaymentType PaymentType { get; set; } = LoanPaymentType.EMI;

        [Range(0.01, double.MaxValue)]
        public decimal Amount { get; set; }

        public PaymentMethod PaymentMode { get; set; } = PaymentMethod.BankTransfer;
        public bool AllowOverpaymentAdjustment { get; set; }
        public decimal? UpdatedMonthlyEmi { get; set; }
        public decimal? UpdatedTotalPayable { get; set; }
        public string? Notes { get; set; }
    }

    public class InvestmentCreateDto
    {
        [Required, MaxLength(150)]
        public string InvestmentName { get; set; } = string.Empty;

        [Required, MaxLength(120)]
        public string Institution { get; set; } = string.Empty;

        public AssetType AssetType { get; set; } = AssetType.FixedDeposit;
        public string? LinkedGoalId { get; set; }
        public DateTime? InvestmentDate { get; set; }

        [Range(0, double.MaxValue)]
        public decimal PrincipalAmount { get; set; }

        public decimal? MonthlyContribution { get; set; }
        public decimal? InterestRate { get; set; }
        public int? TenureMonths { get; set; }
        public int? TenureDays { get; set; }
        public DateTime? MaturityDate { get; set; }
        public decimal? CurrentValue { get; set; }
        public bool IsVerifiedBalance { get; set; } = true;
        public bool AutoRecordMonthly { get; set; }
        public string? ExternalSymbol { get; set; }
        public string? Notes { get; set; }
    }

    public class InvestmentUpdateDto
    {
        [Required, MaxLength(150)]
        public string InvestmentName { get; set; } = string.Empty;

        [Required, MaxLength(120)]
        public string Institution { get; set; } = string.Empty;

        public string? LinkedGoalId { get; set; }
        public decimal? InterestRate { get; set; }
        public int? TenureMonths { get; set; }
        public int? TenureDays { get; set; }
        public DateTime? MaturityDate { get; set; }
        public decimal CurrentValue { get; set; }
        public bool IsVerifiedBalance { get; set; } = true;
        public bool AutoRecordMonthly { get; set; }
        public string? ExternalSymbol { get; set; }
        public InvestmentStatus Status { get; set; } = InvestmentStatus.Active;
        public string? Notes { get; set; }
    }

    public class FinancialGoalCreateDto
    {
        [Required, MaxLength(150)]
        public string GoalName { get; set; } = string.Empty;

        [Required, MaxLength(80)]
        public string Category { get; set; } = "Emergency Fund";

        [Range(1, double.MaxValue)]
        public decimal TargetAmount { get; set; }

        public decimal? ExpectedInflationPercent { get; set; }
        public DateTime TargetDate { get; set; } = DateTime.UtcNow.AddYears(1);
        public string? Notes { get; set; }
    }

    public class FinancialGoalUpdateDto
    {
        [Required, MaxLength(150)]
        public string GoalName { get; set; } = string.Empty;

        [Required, MaxLength(80)]
        public string Category { get; set; } = "Emergency Fund";

        [Range(1, double.MaxValue)]
        public decimal TargetAmount { get; set; }

        public DateTime TargetDate { get; set; }
        public decimal? ExpectedInflationPercent { get; set; }
        public string? Notes { get; set; }
    }

    public class FinancialGoalCloseDto
    {
        public bool CloseLinkedInvestments { get; set; } = true;
    }

    public class GoalCategoryCreateDto
    {
        [Required, MaxLength(80)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? Description { get; set; }
    }

    public class InvestmentTransactionCreateDto
    {
        [Required]
        public string InvestmentId { get; set; } = string.Empty;

        public DateTime? TransactionDate { get; set; }
        public InvestmentTransactionType TransactionType { get; set; } = InvestmentTransactionType.SIP;

        [Range(0.01, double.MaxValue)]
        public decimal Amount { get; set; }

        public decimal? Units { get; set; }
        public string? Notes { get; set; }
    }
}
