using Moq;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.DTOs.ResponseDto;
using FinPulse.Application.Interfaces.Repositories;
using FinPulse.Application.Interfaces.Services;
using FinPulse.Application.Services;
using FinPulse.Application.Services.Calculations;
using FinPulse.Domain.Entities;
using FinPulse.Domain.Enums;
using FinPulse.Domain.Exceptions;
using Xunit;

namespace FinPulse.Application.Tests.Services
{
    public class LoanAndWealthServiceTests
    {
        private readonly LoggingProperties _lp = new() { UserID = "user-1", CompanyId = "comp-1" };

        [Fact]
        public async Task RecordLoanTransactionAsync_RepaymentExceedingBalanceWithoutOverride_ThrowsBadRequest()
        {
            var mockLoanRepo = new Mock<ILoanRepository>();
            var mockCardSvc = new Mock<ICreditCardService>();
            var svc = new LoanService(mockLoanRepo.Object, mockCardSvc.Object, new LoanCalculationService());

            mockLoanRepo.Setup(r => r.GetLoanByIdAsync(_lp, "l1", "user-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Loan { Id = "l1", UserId = "user-1", TotalBorrowed = 50000m, TotalRepaid = 40000m, RemainingBalance = 10000m });

            var dto = new LoanTransactionCreateDto
            {
                LoanId = "l1",
                Description = "Overpayment",
                TransactionType = LoanTransactionType.Repaid,
                Amount = 15000m,
                AllowOverpaymentAdjustment = false
            };

            await Assert.ThrowsAsync<AppException>(() => svc.RecordLoanTransactionAsync(_lp, dto));
        }

        [Fact]
        public async Task RecordLoanTransactionAsync_FullRepayment_ClosesLoanAutomatically()
        {
            var mockLoanRepo = new Mock<ILoanRepository>();
            var mockCardSvc = new Mock<ICreditCardService>();
            var svc = new LoanService(mockLoanRepo.Object, mockCardSvc.Object, new LoanCalculationService());

            var loan = new Loan
            {
                Id = "l1",
                UserId = "user-1",
                TotalBorrowed = 50000m,
                TotalRepaid = 40000m,
                RemainingBalance = 10000m,
                Status = LoanStatus.Active
            };

            mockLoanRepo.Setup(r => r.GetLoanByIdAsync(_lp, "l1", "user-1", It.IsAny<CancellationToken>())).ReturnsAsync(loan);
            mockLoanRepo.Setup(r => r.CreateLoanTransactionAsync(_lp, It.IsAny<LoanTransaction>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((LoggingProperties _, LoanTransaction tx, CancellationToken _) => tx);
            mockLoanRepo.Setup(r => r.UpdateLoanAsync(_lp, It.IsAny<Loan>(), It.IsAny<CancellationToken>())).ReturnsAsync(loan);

            await svc.RecordLoanTransactionAsync(_lp, new LoanTransactionCreateDto
            {
                LoanId = "l1",
                Description = "Final payoff",
                TransactionType = LoanTransactionType.Repaid,
                Amount = 10000m
            });

            Assert.Equal(0m, loan.RemainingBalance);
            Assert.Equal(LoanStatus.Closed, loan.Status);
        }

        [Fact]
        public async Task CreateInvestmentAsync_WithMissingGoal_ThrowsNotFound()
        {
            var mockInvRepo = new Mock<IInvestmentRepository>();
            var mockInvTxRepo = new Mock<IInvestmentTransactionRepository>();
            var mockGoalRepo = new Mock<IFinancialGoalRepository>();
            var mockGoalCatRepo = new Mock<IGoalCategoryRepository>();
            var svc = new WealthService(mockInvRepo.Object, mockInvTxRepo.Object, mockGoalRepo.Object, mockGoalCatRepo.Object, new InvestmentCalculationService(), new GoalCalculationService());

            mockGoalRepo.Setup(r => r.GetGoalByIdAsync(_lp, "missing-goal", "user-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync((FinancialGoal?)null);

            await Assert.ThrowsAsync<AppException>(() => svc.CreateInvestmentAsync(_lp, new InvestmentCreateDto
            {
                InvestmentName = "Test FD",
                Institution = "HDFC",
                AssetType = AssetType.FixedDeposit,
                PrincipalAmount = 50000m,
                LinkedGoalId = "missing-goal"
            }));
        }

        [Fact]
        public async Task GetWealthDashboardAsync_LinkedInvestmentsDoNotDoubleCountPortfolioValue()
        {
            var mockInvRepo = new Mock<IInvestmentRepository>();
            var mockInvTxRepo = new Mock<IInvestmentTransactionRepository>();
            var mockGoalRepo = new Mock<IFinancialGoalRepository>();
            var mockGoalCatRepo = new Mock<IGoalCategoryRepository>();
            var svc = new WealthService(mockInvRepo.Object, mockInvTxRepo.Object, mockGoalRepo.Object, mockGoalCatRepo.Object, new InvestmentCalculationService(), new GoalCalculationService());

            mockInvRepo.Setup(r => r.GetInvestmentsByUserIdAsync(_lp, "user-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Investment>
                {
                    new() { Id = "i1", PrincipalAmount = 100000m, CurrentValue = 110000m, LinkedGoalId = "g1", Status = InvestmentStatus.Active },
                    new() { Id = "i2", PrincipalAmount = 50000m, CurrentValue = 55000m, LinkedGoalId = null, Status = InvestmentStatus.Active }
                });

            mockInvTxRepo.Setup(r => r.GetAllByUserIdAsync(_lp, "user-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<InvestmentTransaction>());
            mockGoalRepo.Setup(r => r.GetGoalsByUserIdAsync(_lp, "user-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<FinancialGoal>
                {
                    new() { Id = "g1", GoalName = "Emergency", TargetAmount = 200000m }
                });

            var dash = await svc.GetWealthDashboardAsync(_lp);

            Assert.Equal(165000m, dash.CurrentPortfolioValue);
            Assert.Single(dash.Goals);
            Assert.Equal(110000m, dash.Goals[0].CurrentValuation);
            Assert.Equal(55m, dash.Goals[0].PercentageFunded);
        }
    }
}
