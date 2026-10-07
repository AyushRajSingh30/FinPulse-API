using System.ComponentModel.DataAnnotations;
using taskmanager.Domain.Enums;

namespace taskmanager.Application.DTOs.RequestDto
{
    public class FinanceTransactionCreateDto
    {
        [Required]
        [Range(0.01, 100000000, ErrorMessage = "Amount must be greater than 0")]
        public decimal Amount { get; set; }

        [Required]
        public FinanceTransactionType TransactionType { get; set; } = FinanceTransactionType.Expense;

        [Required]
        [StringLength(100, MinimumLength = 1)]
        public string Category { get; set; } = string.Empty;

        [StringLength(100)]
        public string? SubCategory { get; set; }

        [Required]
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.UPI;

        public string? CreditCardId { get; set; }

        [StringLength(500)]
        public string Description { get; set; } = string.Empty;

        public DateTime? TransactionDate { get; set; }
    }

    public class FinanceTransactionUpdateDto
    {
        [Required]
        [Range(0.01, 100000000, ErrorMessage = "Amount must be greater than 0")]
        public decimal Amount { get; set; }

        [Required]
        public FinanceTransactionType TransactionType { get; set; }

        [Required]
        [StringLength(100, MinimumLength = 1)]
        public string Category { get; set; } = string.Empty;

        [StringLength(100)]
        public string? SubCategory { get; set; }

        [Required]
        public PaymentMethod PaymentMethod { get; set; }

        public string? CreditCardId { get; set; }

        [StringLength(500)]
        public string Description { get; set; } = string.Empty;

        public DateTime? TransactionDate { get; set; }
    }

    public class FinanceTransactionFilterDto
    {
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public FinanceTransactionType? TransactionType { get; set; }
        public string? Category { get; set; }
        public PaymentMethod? PaymentMethod { get; set; }
        public string? CreditCardId { get; set; }
        public string? SearchQuery { get; set; }
        public string? SortBy { get; set; } = "date_desc"; // date_desc, date_asc, amount_desc, amount_asc
    }

    public class CreditCardCreateDto
    {
        [Required]
        [StringLength(100, MinimumLength = 2)]
        public string CardName { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 2)]
        public string BankName { get; set; } = string.Empty;

        [Required]
        [Range(100, 100000000, ErrorMessage = "Credit limit must be at least ₹100")]
        public decimal CreditLimit { get; set; }

        [Required]
        [Range(1, 31, ErrorMessage = "Billing date must be between 1 and 31")]
        public int BillingDate { get; set; }

        [Required]
        [Range(1, 31, ErrorMessage = "Due date must be between 1 and 31")]
        public int DueDate { get; set; }

        public string Color { get; set; } = "#1e293b";
    }

    public class CreditCardUpdateDto
    {
        [Required]
        [StringLength(100, MinimumLength = 2)]
        public string CardName { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 2)]
        public string BankName { get; set; } = string.Empty;

        [Required]
        [Range(100, 100000000, ErrorMessage = "Credit limit must be at least ₹100")]
        public decimal CreditLimit { get; set; }

        [Required]
        [Range(1, 31, ErrorMessage = "Billing date must be between 1 and 31")]
        public int BillingDate { get; set; }

        [Required]
        [Range(1, 31, ErrorMessage = "Due date must be between 1 and 31")]
        public int DueDate { get; set; }

        public string Color { get; set; } = "#1e293b";

        public bool IsActive { get; set; } = true;
    }

    public class FinanceBudgetCreateDto
    {
        [Required]
        public string Category { get; set; } = string.Empty;

        [Required]
        [Range(1, 10000000, ErrorMessage = "Monthly budget limit must be greater than 0")]
        public decimal MonthlyLimit { get; set; }

        public int Month { get; set; } = 0; // 0 for all months
        public int Year { get; set; } = 0;
    }

    public class FinanceCategoryCreateDto
    {
        [Required]
        [StringLength(100, MinimumLength = 2)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public FinanceTransactionType Type { get; set; } = FinanceTransactionType.Expense;

        public string Group { get; set; } = "Needs";

        public List<string>? SubCategories { get; set; }

        public string? Icon { get; set; }
        public string? Color { get; set; }
    }

    public class RecurringTransactionCreateDto
    {
        [Required]
        [Range(0.01, 100000000)]
        public decimal Amount { get; set; }

        [Required]
        public FinanceTransactionType TransactionType { get; set; } = FinanceTransactionType.Expense;

        [Required]
        public string Category { get; set; } = string.Empty;

        public string? SubCategory { get; set; }

        [Required]
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.BankTransfer;

        public string? CreditCardId { get; set; }

        [StringLength(500)]
        public string Description { get; set; } = string.Empty;

        [Required]
        public RecurringFrequency Frequency { get; set; } = RecurringFrequency.Monthly;

        [Required]
        public DateTime StartDate { get; set; }

        public DateTime? EndDate { get; set; }
    }
}
