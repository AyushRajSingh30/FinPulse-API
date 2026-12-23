namespace FinPulse.Domain.Common
{
    public class AppMessage
    {
        public const string ErrorResponse = " This is internal server error please contact customer support";

        // Success responses
        public const string UserFetchSuccess = "User retrieved successfully.";
        public const string UserCreateSuccess = "User created successfully.";
        public const string UserUpdateSuccess = "User updated successfully.";
        public const string UserDeleteSuccess = "User deleted successfully.";

        // Exception messages
        public const string UserNotFoundFormat = "User with ID '{0}' not found.";
        public const string UserEmailConflictFormat = "User with email '{0}' already exists.";

        // Validation messages
        public const string FirstNameRequired = "First name is required.";
        public const string LastNameRequired = "Last name is required.";
        public const string EmailRequired = "Email is required.";
        public const string InvalidEmailFormat = "Invalid email format.";
        public const string PasswordRequired = "Password is required.";
        public const string PasswordMinLength = "Password must be at least 6 characters long.";
        public const string PhoneCodeRequired = "Phone code is required.";
        public const string PhoneNumberRequired = "Phone number is required.";
        public const string RoleRequired = "User role is required";
        public const string InvalidPaginationParameters = "Page number and page size must be greater than 0.";

        // Azure storage messages
        public const string BlobUploadSuccessFormat = "File '{0}' uploaded successfully.";
        public const string BlobNotFoundFormat = "Blob '{0}' not found.";
        public const string BlobDeleteSuccessFormat = "Blob '{0}' deleted successfully.";

        // Authorization messages
        public const string UnauthorizedResponse = "Unauthorized";

        // Health check messages
        public const string AzureBlobHealthy = "Azure Blob Storage is reachable.";
        public const string AzureBlobUnhealthy = "Azure Blob Storage is not reachable.";
        public const string MongoDbHealthy = "MongoDB is healthy.";
        public const string MongoDbUnhealthy = "MongoDB is unavailable.";

        // Authentication messages
        public const string LoginSuccess = "Login successful.";
        public const string OtpSentSuccess = "OTP has been sent to your email.";
        public const string RegistrationSuccessOtpSent = "Registration successful. An OTP has been sent to your email. Please verify your email to activate your account.";
        public const string InvalidCredentials = "Invalid email or password.";
        public const string AccountLocked = "Account is locked. Please contact support.";
        public const string InvalidOtp = "Invalid or expired OTP.";
        public const string OtpRequired = "OTP code is required.";
        public const string OtpLength = "OTP code must be 6 digits.";

        // IP & OTP attempt security messages
        public const string InvalidRequestOrigin = "Invalid request origin.";
        public const string OtpAttemptsExceeded = "Too many failed attempts. Please request a new OTP.";
        public const string UserNotFound = "User not found or invalid credentials.";

        // ReferenceToken & Session management messages
        public const string InvalidSession = "Invalid or expired session.";
        public const string UserAccountLockedOrNotFound = "User not found or account is locked.";
        public const string SessionTokenMissing = "Session token is missing.";
        public const string SessionRevokedSuccess = "Session revoked successfully.";

        // Registration & verification messages
        public const string EmailNotVerified = "Email is not verified. Please verify your email first.";
        public const string UserNotActive = "User account is inactive.";

        // Invite user messages
        public const string InvalidOrExpiredInviteToken = "Invalid or expired invite token.";
        public const string InvalidInviteToken = "Invalid invite token.";
        public const string InviteTokenExpired = "Invite token has expired.";
        public const string EmailVerifiedSuccess = "Email verified and user activated successfully.";

        // Invite messages
        public const string InviteSentSuccess = "Invite sent successfully.";
        public const string InviteAcceptedSuccess = "Invite accepted successfully. You can now log in.";

        // Company messages
        public const string CompanyFetchSuccess = "Company retrieved successfully.";
        public const string CompanyCreateSuccess = "Company registered successfully.";
        public const string CompanyUpdateSuccess = "Company updated successfully.";
        public const string CompanyDeleteSuccess = "Company deleted successfully.";
        public const string CompanyNotFoundFormat = "Company with ID '{0}' not found.";
        public const string CompanyConflictFormat = "Company with name or email '{0}' already exists.";

        // Dashboard messages
        public const string DashboardAnalyticsSuccess = "Dashboard analytics fetched successfully.";

        // Task messages
        public const string TaskCreateSuccess = "Task created successfully.";
        public const string TaskFetchSuccess = "Task fetched successfully.";
        public const string TaskFetchListSuccess = "Tasks fetched successfully.";
        public const string TaskDashboardAnalyticsSuccess = DashboardAnalyticsSuccess;
        public const string TaskUpdateSuccess = "Task updated successfully.";
        public const string TaskStatusUpdateSuccess = "Task status updated successfully.";
        public const string TaskPinUpdateSuccess = "Task pin updated successfully.";
        public const string TaskDeleteSuccess = "Task deleted successfully.";
        public const string TaskNotFoundFormat = "Task with ID '{0}' was not found.";

        // Timeline messages
        public const string TimelineEventRecordSuccess = "Timeline event recorded successfully.";
        public const string TimelineEventsFetchSuccess = "Timeline events fetched successfully.";
        public const string TimelineEventFetchSuccess = "Timeline event fetched successfully.";
        public const string TimelineEntityEventsFetchSuccess = "Entity timeline events fetched successfully.";
        public const string TimelineUserEventsFetchSuccess = "User timeline events fetched successfully.";
        public const string TimelineEventDeleteSuccess = "Timeline event deleted successfully.";
        public const string TimelineEventNotFoundFormat = "Timeline event with ID '{0}' was not found.";

        // Label messages
        public const string LabelCreateSuccess = "Label created successfully.";
        public const string LabelFetchSuccess = "Label fetched successfully.";
        public const string LabelFetchListSuccess = "Labels fetched successfully.";
        public const string LabelUpdateSuccess = "Label updated successfully.";
        public const string LabelPinUpdateSuccess = "Label pin updated successfully.";
        public const string LabelDeleteSuccess = "Label deleted successfully.";
        public const string LabelNotFoundFormat = "Label with ID '{0}' was not found.";
        public const string LabelNameRequired = "Label name is required.";
        public const string LabelAlreadyExistsFormat = "Label with name '{0}' already exists.";

        // Task validation messages
        public const string TaskContentRequired = "Task must contain at least a title, content, or checklist item.";

        // User conflict & verification messages
        public const string UserAlreadyExistsActive = "User already exists and is active.";
        public const string UserAlreadyVerifiedActive = "User email is already verified and active.";

        // Email Configuration messages
        public const string EmailConfigFetchSuccess = "Email configuration retrieved successfully.";
        public const string EmailConfigSaveSuccess = "Email configuration saved successfully.";
        public const string EmailConfigTestSuccess = "SMTP connection verified successfully! A test email has been dispatched.";
        public const string EmailConfigDeleteSuccess = "Email configuration deleted. Company will now use system fallback.";
        public const string EmailConfigPasswordRequired = "Password / App Password is required for SMTP configuration.";
        public const string EmailConfigTestPasswordRequired = "Password / App Password is required to test SMTP connection.";
        public const string EmailConfigNotFound = "Email configuration not found.";
        public const string EmailConfigTestFailedFormat = "SMTP connection test failed: {0}";

        // Role Permission messages
        public const string RolePermissionUpdateSuccess = "User permissions updated successfully.";
        public const string TargetUserNotFound = "Target user not found.";
        public const string RolePermissionOutsideCompanyForbidden = "Cannot modify permissions for a user outside your company.";
        public const string RolePermissionAdminModifyForbidden = "Admins cannot modify permissions of other Admins or SuperAdmins.";
        public const string ActionPermissionForbidden = "You do not have permission to perform this action.";

        // Notepad messages
        public const string NotepadNotesFetchSuccess = "Notepad notes retrieved successfully.";
        public const string NotepadNoteFetchSuccess = "Note retrieved successfully.";
        public const string NotepadNoteCreateSuccess = "Note created successfully.";
        public const string NotepadNoteUpdateSuccess = "Note saved successfully.";
        public const string NotepadNoteDeleteSuccess = "Note deleted successfully.";
        public const string NotepadNotesReorderSuccess = "Notes reordered successfully.";
        public const string NotepadNoteNotFound = "Note not found or you do not have permission to access it.";
        public const string NotepadNoteLimitReached = "You have reached the maximum limit of 50 active notepad tabs. Please close or delete existing notes before creating new ones.";

        // Finance messages
        public const string TransactionCreateSuccess = "Transaction created successfully.";
        public const string TransactionsFetchSuccess = "Transactions retrieved successfully.";
        public const string TransactionFetchSuccess = "Transaction retrieved successfully.";
        public const string TransactionUpdateSuccess = "Transaction updated successfully.";
        public const string TransactionDeleteSuccess = "Transaction deleted successfully.";
        public const string CreditCardsFetchSuccess = "Credit cards retrieved successfully.";
        public const string CreditCardCreateSuccess = "Credit card created successfully.";
        public const string CreditCardFetchSuccess = "Credit card retrieved successfully.";
        public const string CreditCardUpdateSuccess = "Credit card updated successfully.";
        public const string CreditCardDeleteSuccess = "Credit card deleted successfully.";
        public const string FinanceCategoriesFetchSuccess = "Categories retrieved successfully.";
        public const string FinanceCategoryCreateSuccess = "Category created successfully.";
        public const string FinanceCategoryDeleteSuccess = "Category deleted successfully.";
        public const string BudgetsFetchSuccess = "Budgets retrieved successfully.";
        public const string BudgetSaveSuccess = "Budget saved successfully.";
        public const string BudgetDeleteSuccess = "Budget deleted successfully.";
        public const string RecurringTransactionsFetchSuccess = "Recurring transactions retrieved successfully.";
        public const string RecurringTransactionCreateSuccess = "Recurring transaction created successfully.";
        public const string RecurringTransactionDeleteSuccess = "Recurring transaction deleted successfully.";
        public const string FinanceDashboardAnalyticsSuccess = "Dashboard analytics retrieved successfully.";
        public const string FinanceMonthlySummarySuccess = "Monthly summary retrieved successfully.";
        public const string FinanceYearlySummarySuccess = "Yearly summary retrieved successfully.";
        public const string FinanceCategorySummarySuccess = "Category summary retrieved successfully.";
        public const string FinancePaymentMethodSummarySuccess = "Payment method summary retrieved successfully.";

        // Finance validation & exception format messages
        public const string TransactionNotFoundFormat = "Transaction with ID '{0}' not found.";
        public const string CreditCardNotFoundFormat = "Credit card with ID '{0}' not found.";
        public const string BudgetNotFoundFormat = "Budget with ID '{0}' not found.";
        public const string RecurringTransactionNotFoundFormat = "Recurring rule with ID '{0}' not found.";
        public const string SelectedCreditCardNotFound = "Selected credit card not found.";
        public const string CreditCardRequiredForPaymentMethod = "Credit Card must be selected when Payment Method is Credit Card.";
        public const string AmountMustBePositive = "Amount must be greater than 0.";
        public const string CustomCategoryNotFound = "Custom category not found or is a default category.";
        public const string UserIdentityRequired = "User identity is required.";
        public const string MonthRangeInvalid = "Month must be between 1 and 12.";
        public const string YearRangeInvalid = "Year must be between 1900 and 2100.";

        // Overview, Loan & Wealth messages
        public const string OverviewDashboardFetchSuccess = "Overview dashboard fetched successfully.";
        public const string NetWorthSnapshotCaptureSuccess = "Net worth snapshot captured successfully.";
        public const string LoanDashboardFetchSuccess = "Loan dashboard fetched successfully.";
        public const string LoanCreateSuccess = "Loan created successfully.";
        public const string LoanUpdateSuccess = "Loan updated successfully.";
        public const string LoanCloseSuccess = "Loan closed successfully.";
        public const string LoanReopenSuccess = "Loan reopened successfully.";
        public const string LoanDeleteSuccess = "Loan deleted successfully.";
        public const string LoanTransactionsFetchSuccess = "Loan transactions fetched successfully.";
        public const string AllLoanTransactionsFetchSuccess = "All loan transactions fetched successfully.";
        public const string LoanTransactionRecordSuccess = "Loan transaction recorded successfully.";
        public const string DebtPayoffPlanSuccess = "Debt payoff plan calculated successfully.";
        public const string WealthDashboardFetchSuccess = "Wealth dashboard fetched successfully.";
        public const string InvestmentCreateSuccess = "Investment created successfully.";
        public const string InvestmentUpdateSuccess = "Investment updated successfully.";
        public const string InvestmentDeleteSuccess = "Investment deleted successfully.";
        public const string GoalCreateSuccess = "Financial goal created successfully.";
        public const string GoalUpdateSuccess = "Financial goal updated successfully.";
        public const string GoalDeleteSuccess = "Financial goal deleted successfully.";
        public const string GoalCloseSuccess = "Financial goal closed successfully.";
        public const string GoalCategoriesFetchSuccess = "Goal categories fetched successfully.";
        public const string GoalCategoryCreateSuccess = "Goal category created successfully.";
        public const string GoalCategoryDeleteSuccess = "Goal category deleted successfully.";
        public const string InvestmentTransactionsFetchSuccess = "Investment transactions fetched successfully.";
        public const string InvestmentTransactionRecordSuccess = "Investment transaction recorded successfully.";

        // Overview, Loan & Wealth validation & exception messages
        public const string LoanNotFoundFormat = "Loan with ID '{0}' not found.";
        public const string LoanDeleteWithHistoryNotAllowed = "Loans with repayment history or closed status cannot be deleted. Use Close instead.";
        public const string LoanRepaymentExceedsBalanceFormat = "Repayment amount ({0:F2}) exceeds remaining balance ({1:F2}). Confirm adjustment to proceed.";
        public const string InvestmentNotFoundFormat = "Investment with ID '{0}' not found.";
        public const string GoalNotFoundFormat = "Goal with ID '{0}' not found.";
        public const string GoalCategoryNameRequired = "Goal category name is required.";
        public const string GoalCategoryAlreadyExistsFormat = "Goal category '{0}' already exists.";
        public const string CustomGoalCategoryNotFound = "Custom goal category not found or is a default category.";
    }
}
