namespace FinPulse.Domain.Enums
{
    public enum LoanCategory
    {
        FamilyLoan = 1,
        BankLoan = 2,
        PersonalLoan = 3,
        CreditCardOutstanding = 4,
        VehicleEMI = 5,
        OtherLiability = 6
    }

    public enum LoanStatus
    {
        Active = 1,
        Closed = 2
    }

    public enum LoanTransactionType
    {
        Borrowed = 1,
        Repaid = 2
    }

    public enum LoanInterestType
    {
        None = 1,
        Flat = 2,
        ReducingFixed = 3,
        Floating = 4
    }

    public enum LoanPaymentType
    {
        EMI = 1,
        Prepayment = 2,
        Settlement = 3
    }

    public enum AssetType
    {
        FixedDeposit = 1,
        RecurringDeposit = 2,
        MutualFund = 3,
        StocksETF = 4,
        PPF = 5,
        EPF = 6,
        Gold = 7,
        BankBalance = 8,
        OtherAsset = 9
    }

    public enum InvestmentStatus
    {
        Active = 1,
        Matured = 2,
        Closed = 3
    }

    public enum InvestmentTransactionType
    {
        Buy = 1,
        SIP = 2,
        Dividend = 3,
        Redemption = 4
    }

    public enum GoalCategory
    {
        EmergencyFund = 1,
        LaptopMacBook = 2,
        HomePurchase = 3,
        HomeRenovation = 4,
        Retirement = 5,
        Education = 6,
        WealthAccumulation = 7,
        Other = 8
    }

    public enum GoalStatus
    {
        NotStarted = 1,
        InProgress = 2,
        Funded = 3,
        Closed = 4
    }
}
