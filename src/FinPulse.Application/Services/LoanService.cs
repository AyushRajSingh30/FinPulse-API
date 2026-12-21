using System.Diagnostics;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.DTOs.ResponseDto;
using FinPulse.Application.Interfaces.Repositories;
using FinPulse.Application.Interfaces.Services;
using FinPulse.Application.Logging;
using FinPulse.Domain.Common;
using FinPulse.Domain.Entities;
using FinPulse.Domain.Enums;
using FinPulse.Domain.Exceptions;

namespace FinPulse.Application.Services
{
    using ILogger = Serilog.ILogger;

    public class LoanService : ILoanService
    {
        private readonly ILoanRepository _loanRepository;
        private readonly ICreditCardService _creditCardService;
        private readonly ILoanCalculationService _loanCalc;
        private readonly ILogger? _logger;

        public LoanService(
            ILoanRepository loanRepository,
            ICreditCardService creditCardService,
            ILoanCalculationService loanCalc,
            ILoggerProvider? loggerProvider = null)
        {
            _loanRepository = loanRepository;
            _creditCardService = creditCardService;
            _loanCalc = loanCalc;
            _logger = loggerProvider?.GetLogger<LoanService>();
        }

        public async Task<LoanDashboardDto> GetLoanDashboardAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger?.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetLoanDashboardAsync), watch.ElapsedMilliseconds);
                var userId = EnsureUserId(loggingProperties);
                var loansTask = _loanRepository.GetLoansByUserIdAsync(loggingProperties, userId, cancellationToken);
                var cardsTask = _creditCardService.GetCreditCardsAsync(loggingProperties, cancellationToken);
                await Task.WhenAll(loansTask, cardsTask);

                var loans = loansTask.Result.Select(MapToDto).ToList();
                var ccOutstanding = cardsTask.Result.Sum(c => c.CurrentOutstanding);

                var lenderBreakdown = loans
                    .GroupBy(l => l.Lender)
                    .Select(g => new LenderBreakdownItem
                    {
                        Lender = g.Key,
                        TotalBorrowed = g.Sum(x => x.TotalBorrowed),
                        TotalRepaid = g.Sum(x => x.TotalRepaid),
                        Outstanding = g.Sum(x => x.RemainingBalance)
                    })
                    .OrderByDescending(x => x.Outstanding)
                    .ToList();

                var categoryBreakdown = loans
                    .GroupBy(l => l.CategoryName)
                    .Select(g => new LoanCategoryBreakdownItem
                    {
                        Category = g.Key,
                        Outstanding = g.Sum(x => x.RemainingBalance),
                        Count = g.Count()
                    })
                    .OrderByDescending(x => x.Outstanding)
                    .ToList();

                return new LoanDashboardDto
                {
                    OpeningBalance = loans.Sum(l => l.OpeningBalance),
                    TotalBorrowed = loans.Sum(l => l.TotalBorrowed),
                    TotalRepaid = loans.Sum(l => l.TotalRepaid),
                    TotalOutstanding = loans.Sum(l => l.RemainingBalance),
                    CreditCardOutstanding = ccOutstanding,
                    ActiveLoansCount = loans.Count(l => l.Status == LoanStatus.Active),
                    ClosedLoansCount = loans.Count(l => l.Status == LoanStatus.Closed),
                    Loans = loans,
                    LenderBreakdown = lenderBreakdown,
                    CategoryBreakdown = categoryBreakdown
                };
            }
            catch (Exception ex)
            {
                _logger?.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetLoanDashboardAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger?.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetLoanDashboardAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<LoanResponseDto> CreateLoanAsync(LoggingProperties loggingProperties, LoanCreateDto dto, CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            if (dto.OriginalPrincipal <= 0m) throw AppException.BadRequest(AppMessage.AmountMustBePositive);

            var existing = await _loanRepository.GetLoansByUserIdAsync(loggingProperties, userId, cancellationToken);
            var code = $"LN-{DateTime.UtcNow:yyyy}-{(existing.Count + 1):D3}";
            var opening = dto.OpeningBalance ?? dto.OriginalPrincipal;

            var loan = new Loan
            {
                UserId = userId,
                LoanCode = code,
                LoanName = dto.LoanName.Trim(),
                Lender = dto.Lender.Trim(),
                Category = dto.Category,
                StartDate = dto.StartDate ?? DateTime.UtcNow,
                OpeningBalance = decimal.Round(opening, 2, MidpointRounding.AwayFromZero),
                TotalBorrowed = decimal.Round(dto.OriginalPrincipal, 2, MidpointRounding.AwayFromZero),
                TotalRepaid = 0m,
                RemainingBalance = decimal.Round(dto.OriginalPrincipal, 2, MidpointRounding.AwayFromZero),
                InterestRate = dto.InterestRate,
                MonthlyEmi = dto.MonthlyEmi,
                DueDate = dto.DueDate,
                Status = LoanStatus.Active,
                Notes = dto.Notes,
                CreatedBy = userId,
                ModifiedBy = userId,
                CreatedOn = DateTime.UtcNow,
                ModifiedOn = DateTime.UtcNow
            };

            var created = await _loanRepository.CreateLoanAsync(loggingProperties, loan, cancellationToken);

            // Record initial borrowing entry in LoanTransaction ledger
            await _loanRepository.CreateLoanTransactionAsync(loggingProperties, new LoanTransaction
            {
                UserId = userId,
                LoanId = created.Id,
                TransactionCode = $"LTX-{DateTime.UtcNow:yyyyMMddHHmmss}",
                TransactionDate = created.StartDate,
                Description = $"Initial loan disbursement: {created.LoanName}",
                TransactionType = LoanTransactionType.Borrowed,
                Amount = created.TotalBorrowed,
                PaymentMode = PaymentMethod.BankTransfer,
                Notes = created.Notes,
                CreatedBy = userId,
                ModifiedBy = userId,
                CreatedOn = DateTime.UtcNow,
                ModifiedOn = DateTime.UtcNow
            }, cancellationToken);

            return MapToDto(created);
        }

        public async Task<LoanResponseDto> UpdateLoanAsync(LoggingProperties loggingProperties, string id, LoanUpdateDto dto, CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            var loan = await _loanRepository.GetLoanByIdAsync(loggingProperties, id, userId, cancellationToken)
                ?? throw AppException.NotFound(string.Format(AppMessage.LoanNotFoundFormat, id));

            loan.LoanName = dto.LoanName.Trim();
            loan.Lender = dto.Lender.Trim();
            loan.Category = dto.Category;
            loan.InterestRate = dto.InterestRate;
            loan.MonthlyEmi = dto.MonthlyEmi;
            loan.DueDate = dto.DueDate;
            loan.Notes = dto.Notes;
            loan.ModifiedBy = userId;
            loan.ModifiedOn = DateTime.UtcNow;

            await _loanRepository.UpdateLoanAsync(loggingProperties, loan, cancellationToken);
            return MapToDto(loan);
        }

        public async Task<LoanResponseDto> CloseLoanAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            var loan = await _loanRepository.GetLoanByIdAsync(loggingProperties, id, userId, cancellationToken)
                ?? throw AppException.NotFound(string.Format(AppMessage.LoanNotFoundFormat, id));

            loan.Status = LoanStatus.Closed;
            loan.ModifiedBy = userId;
            loan.ModifiedOn = DateTime.UtcNow;
            await _loanRepository.UpdateLoanAsync(loggingProperties, loan, cancellationToken);
            return MapToDto(loan);
        }

        public async Task<LoanResponseDto> ReopenLoanAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            var loan = await _loanRepository.GetLoanByIdAsync(loggingProperties, id, userId, cancellationToken)
                ?? throw AppException.NotFound(string.Format(AppMessage.LoanNotFoundFormat, id));

            loan.Status = LoanStatus.Active;
            loan.ModifiedBy = userId;
            loan.ModifiedOn = DateTime.UtcNow;
            await _loanRepository.UpdateLoanAsync(loggingProperties, loan, cancellationToken);
            return MapToDto(loan);
        }

        public async Task<bool> DeleteLoanAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            var deleted = await _loanRepository.DeleteLoanAsync(loggingProperties, id, userId, cancellationToken);
            if (!deleted) throw AppException.NotFound(string.Format(AppMessage.LoanNotFoundFormat, id));
            return true;
        }

        public async Task<List<LoanTransactionResponseDto>> GetLoanTransactionsAsync(LoggingProperties loggingProperties, string loanId, CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            var items = await _loanRepository.GetLoanTransactionsAsync(loggingProperties, loanId, userId, cancellationToken);
            return items.Select(MapTxToDto).ToList();
        }

        public async Task<List<LoanTransactionResponseDto>> GetAllLoanTransactionsAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            var items = await _loanRepository.GetAllLoanTransactionsByUserIdAsync(loggingProperties, userId, cancellationToken);
            return items.Select(MapTxToDto).ToList();
        }

        public async Task<LoanTransactionResponseDto> RecordLoanTransactionAsync(LoggingProperties loggingProperties, LoanTransactionCreateDto dto, CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            if (dto.Amount <= 0m) throw AppException.BadRequest(AppMessage.AmountMustBePositive);

            var loan = await _loanRepository.GetLoanByIdAsync(loggingProperties, dto.LoanId, userId, cancellationToken)
                ?? throw AppException.NotFound(string.Format(AppMessage.LoanNotFoundFormat, dto.LoanId));

            if (dto.TransactionType == LoanTransactionType.Repaid &&
                dto.Amount > loan.RemainingBalance &&
                !dto.AllowOverpaymentAdjustment)
            {
                throw AppException.BadRequest(
                    string.Format(AppMessage.LoanRepaymentExceedsBalanceFormat, dto.Amount, loan.RemainingBalance));
            }

            if (dto.TransactionType == LoanTransactionType.Borrowed)
            {
                loan.TotalBorrowed += decimal.Round(dto.Amount, 2, MidpointRounding.AwayFromZero);
                loan.Status = LoanStatus.Active;
            }
            else
            {
                loan.TotalRepaid += decimal.Round(dto.Amount, 2, MidpointRounding.AwayFromZero);
            }

            loan.RemainingBalance = _loanCalc.CalculateRemainingBalance(loan.TotalBorrowed, loan.TotalRepaid);
            if (loan.RemainingBalance <= 0m && dto.TransactionType == LoanTransactionType.Repaid)
            {
                loan.Status = LoanStatus.Closed;
            }
            loan.ModifiedBy = userId;
            loan.ModifiedOn = DateTime.UtcNow;

            var tx = new LoanTransaction
            {
                UserId = userId,
                LoanId = loan.Id,
                TransactionCode = $"LTX-{DateTime.UtcNow:yyyyMMddHHmmssfff}",
                TransactionDate = dto.TransactionDate ?? DateTime.UtcNow,
                Description = dto.Description.Trim(),
                TransactionType = dto.TransactionType,
                Amount = decimal.Round(dto.Amount, 2, MidpointRounding.AwayFromZero),
                PaymentMode = dto.PaymentMode,
                Notes = dto.Notes,
                CreatedBy = userId,
                ModifiedBy = userId,
                CreatedOn = DateTime.UtcNow,
                ModifiedOn = DateTime.UtcNow
            };

            await _loanRepository.CreateLoanTransactionAsync(loggingProperties, tx, cancellationToken);
            await _loanRepository.UpdateLoanAsync(loggingProperties, loan, cancellationToken);

            return MapTxToDto(tx);
        }

        public async Task<DebtPayoffPlanDto> GetDebtPayoffPlanAsync(
            LoggingProperties loggingProperties,
            decimal extraMonthlyPayment,
            string strategy,
            CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            var loans = await _loanRepository.GetLoansByUserIdAsync(loggingProperties, userId, cancellationToken);
            return _loanCalc.CalculatePayoffPlan(loans, extraMonthlyPayment, strategy);
        }

        private LoanResponseDto MapToDto(Loan loan) => new()
        {
            Id = loan.Id,
            LoanCode = loan.LoanCode,
            LoanName = loan.LoanName,
            Lender = loan.Lender,
            Category = loan.Category,
            CategoryName = loan.Category.ToString(),
            StartDate = loan.StartDate,
            OpeningBalance = loan.OpeningBalance,
            TotalBorrowed = loan.TotalBorrowed,
            TotalRepaid = loan.TotalRepaid,
            RemainingBalance = loan.RemainingBalance,
            RepaymentProgressPercentage = _loanCalc.CalculateRepaymentProgress(loan.TotalBorrowed, loan.TotalRepaid),
            InterestRate = loan.InterestRate,
            MonthlyEmi = loan.MonthlyEmi,
            DueDate = loan.DueDate,
            Status = loan.Status,
            Notes = loan.Notes
        };

        private static LoanTransactionResponseDto MapTxToDto(LoanTransaction tx) => new()
        {
            Id = tx.Id,
            LoanId = tx.LoanId,
            TransactionCode = tx.TransactionCode,
            TransactionDate = tx.TransactionDate,
            Description = tx.Description,
            TransactionType = tx.TransactionType,
            Amount = tx.Amount,
            PaymentMode = tx.PaymentMode,
            Notes = tx.Notes
        };

        private static string EnsureUserId(LoggingProperties loggingProperties)
        {
            if (string.IsNullOrWhiteSpace(loggingProperties.UserID))
                throw AppException.Unauthorized(AppMessage.UserIdentityRequired);
            return loggingProperties.UserID;
        }
    }
}
