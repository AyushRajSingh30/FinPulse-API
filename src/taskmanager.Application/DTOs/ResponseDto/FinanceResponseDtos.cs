using taskmanager.Domain.Enums;

namespace taskmanager.Application.DTOs.ResponseDto
{
    public class FinanceTransactionResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public FinanceTransactionType TransactionType { get; set; }
        public string TransactionTypeName { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string? SubCategory { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        public string PaymentMethodName { get; set; } = string.Empty;
        public string? CreditCardId { get; set; }
        public string? CreditCardName { get; set; }
        public string Description { get; set; } = string.Empty;
        public DateTime TransactionDate { get; set; }
        public DateTime CreatedOn { get; set; }
        public DateTime ModifiedOn { get; set; }
    }

    public class CreditCardResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string CardName { get; set; } = string.Empty;
        public string BankName { get; set; } = string.Empty;
        public decimal CreditLimit { get; set; }
        public int BillingDate { get; set; }
        public int DueDate { get; set; }
        public string Color { get; set; } = "#1e293b";
        public bool IsActive { get; set; }
        public decimal CurrentOutstanding { get; set; }
        public decimal AvailableLimit { get; set; }
        public decimal UtilizationPercentage { get; set; }
    }

    public class FinanceCategoryResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string? UserId { get; set; }
        public string Name { get; set; } = string.Empty;
        public FinanceTransactionType Type { get; set; }
        public string Group { get; set; } = string.Empty;
        public List<string> SubCategories { get; set; } = new();
        public string? Icon { get; set; }
        public string? Color { get; set; }
        public bool IsCustom { get; set; }
    }

    public class FinanceBudgetStatusDto
    {
        public string Id { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public decimal MonthlyLimit { get; set; }
        public decimal CurrentSpent { get; set; }
        public decimal RemainingBudget { get; set; }
        public decimal UtilizationPercentage { get; set; }
        public bool IsExceeded { get; set; }
        public int Month { get; set; }
        public int Year { get; set; }
    }

    public class RecurringTransactionResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public FinanceTransactionType TransactionType { get; set; }
        public string Category { get; set; } = string.Empty;
        public string? SubCategory { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        public string? CreditCardId { get; set; }
        public string Description { get; set; } = string.Empty;
        public RecurringFrequency Frequency { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool IsActive { get; set; }
        public DateTime? LastProcessedDate { get; set; }
    }

    public class CategorySummaryItem
    {
        public string Category { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public decimal Percentage { get; set; }
        public int TransactionCount { get; set; }
        public string? Color { get; set; }
        public List<SubCategorySummaryItem> SubCategories { get; set; } = new();
    }

    public class SubCategorySummaryItem
    {
        public string SubCategory { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public int TransactionCount { get; set; }
    }

    public class PaymentMethodSummaryItem
    {
        public PaymentMethod PaymentMethod { get; set; }
        public string MethodName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public decimal Percentage { get; set; }
        public int TransactionCount { get; set; }
    }

    public class MonthTrendItem
    {
        public int Month { get; set; }
        public int Year { get; set; }
        public string MonthName { get; set; } = string.Empty;
        public decimal Income { get; set; }
        public decimal Expenses { get; set; }
        public decimal Investments { get; set; }
        public decimal NetRemaining { get; set; }
    }

    public class DailyTrendItem
    {
        public string Date { get; set; } = string.Empty;
        public decimal Expenses { get; set; }
        public decimal Income { get; set; }
    }

    public class CreditCardsSummaryDto
    {
        public decimal TotalCreditLimit { get; set; }
        public decimal TotalOutstanding { get; set; }
        public decimal TotalAvailableLimit { get; set; }
        public decimal TotalUtilizationPercentage { get; set; }
        public List<CreditCardResponseDto> Cards { get; set; } = new();
    }

    public class PreviousMonthComparisonDto
    {
        public decimal PreviousMonthExpenses { get; set; }
        public decimal CurrentMonthExpenses { get; set; }
        public decimal ExpenseDifference { get; set; }
        public decimal PercentageChange { get; set; }
    }

    public class FinanceDashboardDto
    {
        public decimal TotalIncome { get; set; }
        public decimal TotalExpenses { get; set; }
        public decimal TotalInvestments { get; set; }
        public decimal TotalTransfers { get; set; }
        public decimal NetRemaining { get; set; }
        public decimal SavingsRatePercentage { get; set; }

        public PreviousMonthComparisonDto Comparison { get; set; } = new();
        public List<CategorySummaryItem> CategoryBreakdown { get; set; } = new();
        public List<CategorySummaryItem> InvestmentBreakdown { get; set; } = new();
        public List<PaymentMethodSummaryItem> PaymentMethodBreakdown { get; set; } = new();
        public CreditCardsSummaryDto CreditCardsSummary { get; set; } = new();
        public List<MonthTrendItem> MonthlyTrend { get; set; } = new();
        public List<DailyTrendItem> DailyTrend { get; set; } = new();
        public List<FinanceTransactionResponseDto> RecentTransactions { get; set; } = new();
        public List<FinanceBudgetStatusDto> ActiveBudgets { get; set; } = new();
    }

    public class FinanceMonthlySummaryDto
    {
        public int Month { get; set; }
        public int Year { get; set; }
        public string MonthName { get; set; } = string.Empty;
        public decimal TotalIncome { get; set; }
        public decimal TotalExpenses { get; set; }
        public decimal TotalInvestments { get; set; }
        public decimal TotalTransfers { get; set; }
        public decimal NetRemaining { get; set; }
        public PreviousMonthComparisonDto Comparison { get; set; } = new();
        public List<CategorySummaryItem> CategoryBreakdown { get; set; } = new();
        public List<PaymentMethodSummaryItem> PaymentMethodBreakdown { get; set; } = new();
        public List<DailyTrendItem> DailyBreakdown { get; set; } = new();
    }

    public class FinanceYearlySummaryDto
    {
        public int Year { get; set; }
        public decimal TotalIncome { get; set; }
        public decimal TotalExpenses { get; set; }
        public decimal TotalInvestments { get; set; }
        public decimal NetRemaining { get; set; }
        public List<MonthTrendItem> MonthlyBreakdown { get; set; } = new();
        public List<CategorySummaryItem> TopExpenseCategories { get; set; } = new();
        public List<CategorySummaryItem> TopInvestmentCategories { get; set; } = new();
    }

    public class FinanceTransactionsPagedDto
    {
        public List<FinanceTransactionResponseDto> Items { get; set; } = new();
        public long TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
    }
}
