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

                var activeLoans = loans.Where(l => l.Status == LoanStatus.Active).ToList();

                return new LoanDashboardDto
                {
                    OpeningBalance = activeLoans.Sum(l => l.OpeningBalance),
                    TotalBorrowed = activeLoans.Sum(l => l.TotalBorrowed),
                    TotalRepaid = activeLoans.Sum(l => l.TotalRepaid),
                    TotalOutstanding = activeLoans.Sum(l => l.RemainingBalance),
                    CreditCardOutstanding = ccOutstanding,
                    ActiveLoansCount = activeLoans.Count,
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
            var principal = decimal.Round(dto.OriginalPrincipal, 2, MidpointRounding.AwayFromZero);
            var opening = dto.OpeningBalance ?? principal;

            var summary = _loanCalc.CalculateLoanSummary(
                principal,
                dto.InterestType,
                dto.InterestRate,
                dto.TenureMonths,
                dto.MonthlyEmi,
                dto.TotalPayable);

            var loan = new Loan
            {
                UserId = userId,
                LoanCode = code,
                LoanName = dto.LoanName.Trim(),
                Lender = dto.Lender.Trim(),
                Category = dto.Category,
                StartDate = dto.StartDate ?? DateTime.UtcNow,
                OpeningBalance = decimal.Round(opening, 2, MidpointRounding.AwayFromZero),
                TotalBorrowed = principal,
                TotalRepaid = 0m,
                TotalPayable = summary.TotalPayable,
                RemainingPrincipal = principal,
                TotalInterestPaid = 0m,
                IsCustomTotalPayable = dto.TotalPayable.HasValue && dto.TotalPayable.Value > 0m,
                RemainingBalance = summary.TotalPayable,
                InterestType = dto.InterestType,
                TenureMonths = dto.TenureMonths ?? summary.EstimatedTenureMonths,
                InterestRate = dto.InterestRate,
                MonthlyEmi = dto.MonthlyEmi ?? (summary.MonthlyEmi > 0m ? summary.MonthlyEmi : null),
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
            loan.InterestType = dto.InterestType;
            loan.TenureMonths = dto.TenureMonths;
            loan.InterestRate = dto.InterestRate;
            loan.MonthlyEmi = dto.MonthlyEmi;
            loan.DueDate = dto.DueDate;
            loan.Notes = dto.Notes;

            var summary = _loanCalc.CalculateLoanSummary(
                loan.TotalBorrowed,
                dto.InterestType,
                dto.InterestRate,
                dto.TenureMonths,
                dto.MonthlyEmi,
                dto.TotalPayable);

            loan.TotalPayable = summary.TotalPayable;
            loan.IsCustomTotalPayable = dto.TotalPayable.HasValue && dto.TotalPayable.Value > 0m;
            if (!loan.TenureMonths.HasValue && summary.EstimatedTenureMonths.HasValue)
                loan.TenureMonths = summary.EstimatedTenureMonths;
            if (!loan.MonthlyEmi.HasValue && summary.MonthlyEmi > 0m)
                loan.MonthlyEmi = summary.MonthlyEmi;

            loan.RemainingBalance = _loanCalc.CalculateRemainingBalance(loan.TotalPayable, loan.TotalRepaid);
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

            if (loan.RemainingBalance > 0m)
            {
                loan.WaivedAmount += loan.RemainingBalance;
                loan.RemainingBalance = 0m;
                loan.RemainingPrincipal = 0m;
            }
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

            var effectiveTotalPayable = loan.TotalPayable > 0m ? loan.TotalPayable : loan.TotalBorrowed;
            loan.WaivedAmount = 0m;
            loan.RemainingBalance = _loanCalc.CalculateRemainingBalance(effectiveTotalPayable, loan.TotalRepaid);
            loan.RemainingPrincipal = Math.Max(0m, decimal.Round(loan.TotalBorrowed - Math.Max(0m, loan.TotalRepaid - loan.TotalInterestPaid), 2, MidpointRounding.AwayFromZero));
            loan.Status = LoanStatus.Active;
            loan.ModifiedBy = userId;
            loan.ModifiedOn = DateTime.UtcNow;
            await _loanRepository.UpdateLoanAsync(loggingProperties, loan, cancellationToken);
            return MapToDto(loan);
        }

        public async Task<bool> DeleteLoanAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            var loan = await _loanRepository.GetLoanByIdAsync(loggingProperties, id, userId, cancellationToken)
                ?? throw AppException.NotFound(string.Format(AppMessage.LoanNotFoundFormat, id));

            if (loan.TotalRepaid > 0m || loan.Status == LoanStatus.Closed)
            {
                throw AppException.BadRequest("Loans with repayment history or closed status cannot be deleted. Use Close instead.");
            }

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

            var effectiveTotalPayable = loan.TotalPayable > 0m ? loan.TotalPayable : loan.TotalBorrowed;
            if (loan.RemainingPrincipal <= 0m && loan.TotalRepaid == 0m)
            {
                loan.RemainingPrincipal = loan.TotalBorrowed;
            }

            if (dto.TransactionType == LoanTransactionType.Repaid &&
                dto.Amount > loan.RemainingBalance &&
                !dto.AllowOverpaymentAdjustment)
            {
                throw AppException.BadRequest(
                    string.Format(AppMessage.LoanRepaymentExceedsBalanceFormat, dto.Amount, loan.RemainingBalance));
            }

            decimal principalComp = 0m;
            decimal interestComp = 0m;
            var roundedAmount = decimal.Round(dto.Amount, 2, MidpointRounding.AwayFromZero);

            if (dto.TransactionType == LoanTransactionType.Borrowed)
            {
                loan.TotalBorrowed += roundedAmount;
                loan.RemainingPrincipal += roundedAmount;

                if (dto.UpdatedMonthlyEmi.HasValue && dto.UpdatedMonthlyEmi.Value > 0m)
                {
                    loan.MonthlyEmi = decimal.Round(dto.UpdatedMonthlyEmi.Value, 2, MidpointRounding.AwayFromZero);
                }

                if (dto.UpdatedTotalPayable.HasValue && dto.UpdatedTotalPayable.Value > 0m)
                {
                    effectiveTotalPayable = decimal.Round(dto.UpdatedTotalPayable.Value, 2, MidpointRounding.AwayFromZero);
                    loan.IsCustomTotalPayable = true;
                }
                else if (loan.InterestType is LoanInterestType.ReducingFixed or LoanInterestType.Floating && !loan.IsCustomTotalPayable)
                {
                    var remainingSummary = _loanCalc.CalculateLoanSummary(
                        loan.RemainingPrincipal,
                        loan.InterestType,
                        loan.InterestRate,
                        null,
                        loan.MonthlyEmi);
                    effectiveTotalPayable = decimal.Round(loan.TotalRepaid + remainingSummary.TotalPayable, 2, MidpointRounding.AwayFromZero);
                }
                else
                {
                    effectiveTotalPayable += roundedAmount;
                }

                loan.TotalPayable = effectiveTotalPayable;
                loan.Status = LoanStatus.Active;
            }
            else
            {
                (principalComp, interestComp) = _loanCalc.SplitRepayment(loan, roundedAmount, dto.PaymentType);
                loan.TotalRepaid += roundedAmount;
                loan.RemainingPrincipal = Math.Max(0m, decimal.Round(loan.RemainingPrincipal - principalComp, 2, MidpointRounding.AwayFromZero));
                loan.TotalInterestPaid += interestComp;

                // Advance / Prepayment on Reducing or Floating loans reduces future interest and shrinks TotalPayable
                if (dto.PaymentType == LoanPaymentType.Prepayment &&
                    loan.InterestType is LoanInterestType.ReducingFixed or LoanInterestType.Floating &&
                    !loan.IsCustomTotalPayable)
                {
                    var remainingSummary = _loanCalc.CalculateLoanSummary(
                        loan.RemainingPrincipal,
                        loan.InterestType,
                        loan.InterestRate,
                        null,
                        loan.MonthlyEmi);
                    effectiveTotalPayable = decimal.Round(loan.TotalRepaid + remainingSummary.TotalPayable, 2, MidpointRounding.AwayFromZero);
                }

                loan.TotalPayable = effectiveTotalPayable;
            }

            if (dto.TransactionType == LoanTransactionType.Repaid && dto.PaymentType == LoanPaymentType.Settlement)
            {
                var beforeSettlementRemaining = _loanCalc.CalculateRemainingBalance(effectiveTotalPayable, (loan.TotalRepaid - roundedAmount) + loan.WaivedAmount);
                var waived = Math.Max(0m, decimal.Round(beforeSettlementRemaining - roundedAmount, 2, MidpointRounding.AwayFromZero));
                loan.WaivedAmount += waived;
                loan.RemainingPrincipal = 0m;
                loan.RemainingBalance = 0m;
                loan.Status = LoanStatus.Closed;
            }
            else
            {
                loan.RemainingBalance = _loanCalc.CalculateRemainingBalance(effectiveTotalPayable, loan.TotalRepaid + loan.WaivedAmount);
                if (loan.RemainingBalance <= 0m && dto.TransactionType == LoanTransactionType.Repaid)
                {
                    loan.Status = LoanStatus.Closed;
                }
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
                PaymentType = dto.PaymentType,
                Amount = roundedAmount,
                PrincipalComponent = principalComp,
                InterestComponent = interestComp,
                PaymentMode = dto.PaymentMode,
                Notes = dto.Notes,
                CreatedBy = userId,
                ModifiedBy = userId,
                CreatedOn = DateTime.UtcNow,
                ModifiedOn = DateTime.UtcNow
            };

            await Task.WhenAll(
                _loanRepository.CreateLoanTransactionAsync(loggingProperties, tx, cancellationToken),
                _loanRepository.UpdateLoanAsync(loggingProperties, loan, cancellationToken));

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

        private LoanResponseDto MapToDto(Loan loan)
        {
            var effectiveTotalPayable = loan.TotalPayable > 0m ? loan.TotalPayable : loan.TotalBorrowed;
            var effectiveRemainingPrincipal = loan.RemainingPrincipal > 0m || loan.TotalRepaid > 0m
                ? loan.RemainingPrincipal
                : loan.TotalBorrowed;

            return new()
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
                TotalPayable = effectiveTotalPayable,
                TotalInterest = Math.Max(0m, decimal.Round(effectiveTotalPayable - loan.TotalBorrowed, 2, MidpointRounding.AwayFromZero)),
                TotalRepaid = loan.TotalRepaid,
                RemainingBalance = loan.RemainingBalance,
                RemainingPrincipal = effectiveRemainingPrincipal,
                TotalInterestPaid = loan.TotalInterestPaid,
                WaivedAmount = loan.WaivedAmount,
                RepaymentProgressPercentage = _loanCalc.CalculateRepaymentProgress(effectiveTotalPayable, loan.TotalRepaid + loan.WaivedAmount),
                InterestType = loan.InterestType,
                TenureMonths = loan.TenureMonths,
                IsCustomTotalPayable = loan.IsCustomTotalPayable,
                InterestRate = loan.InterestRate,
                MonthlyEmi = loan.MonthlyEmi,
                DueDate = loan.DueDate,
                Status = loan.Status,
                Notes = loan.Notes
            };
        }

        private static LoanTransactionResponseDto MapTxToDto(LoanTransaction tx) => new()
        {
            Id = tx.Id,
            LoanId = tx.LoanId,
            TransactionCode = tx.TransactionCode,
            TransactionDate = tx.TransactionDate,
            Description = tx.Description,
            TransactionType = tx.TransactionType,
            PaymentType = tx.PaymentType,
            Amount = tx.Amount,
            PrincipalComponent = tx.PrincipalComponent,
            InterestComponent = tx.InterestComponent,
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
