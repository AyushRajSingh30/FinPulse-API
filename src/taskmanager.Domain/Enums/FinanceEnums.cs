namespace taskmanager.Domain.Enums
{
    public enum FinanceTransactionType
    {
        Expense = 1,
        Income = 2,
        Investment = 3,
        Transfer = 4,
        CreditCardPayment = 5
    }

    public enum PaymentMethod
    {
        Cash = 1,
        UPI = 2,
        CreditCard = 3,
        DebitCard = 4,
        BankTransfer = 5,
        Other = 6
    }

    public enum RecurringFrequency
    {
        Daily = 1,
        Weekly = 2,
        Monthly = 3,
        Yearly = 4
    }
}
