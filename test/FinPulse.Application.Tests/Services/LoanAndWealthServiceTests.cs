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

        [Fact]
        public async Task CloseGoalAsync_WithCloseLinkedInvestments_ClosesInvestmentsAndPreservesGoalAmount()
        {
            var mockInvRepo = new Mock<IInvestmentRepository>();
            var mockInvTxRepo = new Mock<IInvestmentTransactionRepository>();
            var mockGoalRepo = new Mock<IFinancialGoalRepository>();
            var mockGoalCatRepo = new Mock<IGoalCategoryRepository>();
            var svc = new WealthService(mockInvRepo.Object, mockInvTxRepo.Object, mockGoalRepo.Object, mockGoalCatRepo.Object, new InvestmentCalculationService(), new GoalCalculationService());

            var goal = new FinancialGoal { Id = "g1", UserId = "user-1", GoalName = "Buy Mobile", TargetAmount = 50000m };
            var inv1 = new Investment { Id = "i1", UserId = "user-1", PrincipalAmount = 50000m, CurrentValue = 50000m, LinkedGoalId = "g1", Status = InvestmentStatus.Active };
            var inv2 = new Investment { Id = "i2", UserId = "user-1", PrincipalAmount = 100000m, CurrentValue = 100000m, LinkedGoalId = null, Status = InvestmentStatus.Active };

            mockGoalRepo.Setup(r => r.GetGoalByIdAsync(_lp, "g1", "user-1", It.IsAny<CancellationToken>())).ReturnsAsync(goal);
            mockGoalRepo.Setup(r => r.UpdateGoalAsync(_lp, It.IsAny<FinancialGoal>(), It.IsAny<CancellationToken>())).ReturnsAsync(goal);
            mockGoalRepo.Setup(r => r.GetGoalsByUserIdAsync(_lp, "user-1", It.IsAny<CancellationToken>())).ReturnsAsync(new List<FinancialGoal> { goal });

            mockInvRepo.Setup(r => r.GetInvestmentsByUserIdAsync(_lp, "user-1", It.IsAny<CancellationToken>())).ReturnsAsync(new List<Investment> { inv1, inv2 });
            mockInvRepo.Setup(r => r.UpdateInvestmentAsync(_lp, It.IsAny<Investment>(), It.IsAny<CancellationToken>())).ReturnsAsync((LoggingProperties _, Investment i, CancellationToken _) => i);
            mockInvTxRepo.Setup(r => r.GetAllByUserIdAsync(_lp, "user-1", It.IsAny<CancellationToken>())).ReturnsAsync(new List<InvestmentTransaction>());

            var closed = await svc.CloseGoalAsync(_lp, "g1", new FinancialGoalCloseDto { CloseLinkedInvestments = true });
            var dash = await svc.GetWealthDashboardAsync(_lp);

            Assert.True(closed.IsClosed);
            Assert.Equal(GoalStatus.Closed, closed.Status);
            Assert.Equal(50000m, closed.CurrentValuation);
            Assert.Equal(InvestmentStatus.Closed, inv1.Status);
            Assert.Equal(100000m, dash.CurrentPortfolioValue); // 50k removed from Total Wealth
            Assert.Equal(50000m, dash.Goals[0].CurrentValuation); // Goal still shows 50k achieved
        }

        [Fact]
        public async Task DeleteGoalAsync_UnlinksInvestmentsAndKeepsThemInWealth()
        {
            var mockInvRepo = new Mock<IInvestmentRepository>();
            var mockInvTxRepo = new Mock<IInvestmentTransactionRepository>();
            var mockGoalRepo = new Mock<IFinancialGoalRepository>();
            var mockGoalCatRepo = new Mock<IGoalCategoryRepository>();
            var svc = new WealthService(mockInvRepo.Object, mockInvTxRepo.Object, mockGoalRepo.Object, mockGoalCatRepo.Object, new InvestmentCalculationService(), new GoalCalculationService());

            var inv1 = new Investment { Id = "i1", UserId = "user-1", PrincipalAmount = 50000m, CurrentValue = 50000m, LinkedGoalId = "g1", Status = InvestmentStatus.Active };
            mockGoalRepo.Setup(r => r.DeleteGoalAsync(_lp, "g1", "user-1", It.IsAny<CancellationToken>())).ReturnsAsync(true);
            mockInvRepo.Setup(r => r.GetInvestmentsByUserIdAsync(_lp, "user-1", It.IsAny<CancellationToken>())).ReturnsAsync(new List<Investment> { inv1 });
            mockInvRepo.Setup(r => r.UpdateInvestmentAsync(_lp, It.IsAny<Investment>(), It.IsAny<CancellationToken>())).ReturnsAsync(inv1);

            var result = await svc.DeleteGoalAsync(_lp, "g1");

            Assert.True(result);
            Assert.Null(inv1.LinkedGoalId);
            Assert.Equal(InvestmentStatus.Active, inv1.Status);
        }

        [Fact]
        public async Task RecordLoanTransactionAsync_PrepaymentOnReducingLoan_ReducesPrincipalAndTotalPayable()
        {
            var mockLoanRepo = new Mock<ILoanRepository>();
            var mockCardSvc = new Mock<ICreditCardService>();
            var svc = new LoanService(mockLoanRepo.Object, mockCardSvc.Object, new LoanCalculationService());

            var loan = new Loan
            {
                Id = "l1",
                UserId = "user-1",
                TotalBorrowed = 100000m,
                TotalPayable = 112000m,
                RemainingPrincipal = 100000m,
                RemainingBalance = 112000m,
                InterestType = LoanInterestType.ReducingFixed,
                InterestRate = 12m,
                MonthlyEmi = 10000m,
                Status = LoanStatus.Active
            };

            mockLoanRepo.Setup(r => r.GetLoanByIdAsync(_lp, "l1", "user-1", It.IsAny<CancellationToken>())).ReturnsAsync(loan);
            mockLoanRepo.Setup(r => r.CreateLoanTransactionAsync(_lp, It.IsAny<LoanTransaction>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((LoggingProperties _, LoanTransaction tx, CancellationToken _) => tx);
            mockLoanRepo.Setup(r => r.UpdateLoanAsync(_lp, It.IsAny<Loan>(), It.IsAny<CancellationToken>())).ReturnsAsync(loan);

            var tx = await svc.RecordLoanTransactionAsync(_lp, new LoanTransactionCreateDto
            {
                LoanId = "l1",
                Description = "Advance prepayment",
                TransactionType = LoanTransactionType.Repaid,
                PaymentType = LoanPaymentType.Prepayment,
                Amount = 50000m
            });

            Assert.Equal(50000m, tx.PrincipalComponent);
            Assert.Equal(0m, tx.InterestComponent);
            Assert.Equal(50000m, loan.RemainingPrincipal);
            Assert.True(loan.TotalPayable < 112000m); // Interest savings shrunk TotalPayable
        }

        [Fact]
        public async Task RecordLoanTransactionAsync_TopUpBorrowedOnClosedLoan_ReopensAndIncreasesBalances()
        {
            var mockLoanRepo = new Mock<ILoanRepository>();
            var mockCardSvc = new Mock<ICreditCardService>();
            var svc = new LoanService(mockLoanRepo.Object, mockCardSvc.Object, new LoanCalculationService());

            var loan = new Loan
            {
                Id = "l1",
                UserId = "user-1",
                TotalBorrowed = 20000m,
                TotalPayable = 20000m,
                TotalRepaid = 20000m,
                RemainingPrincipal = 0m,
                RemainingBalance = 0m,
                InterestType = LoanInterestType.None,
                Status = LoanStatus.Closed
            };

            mockLoanRepo.Setup(r => r.GetLoanByIdAsync(_lp, "l1", "user-1", It.IsAny<CancellationToken>())).ReturnsAsync(loan);
            mockLoanRepo.Setup(r => r.CreateLoanTransactionAsync(_lp, It.IsAny<LoanTransaction>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((LoggingProperties _, LoanTransaction tx, CancellationToken _) => tx);
            mockLoanRepo.Setup(r => r.UpdateLoanAsync(_lp, It.IsAny<Loan>(), It.IsAny<CancellationToken>())).ReturnsAsync(loan);

            await svc.RecordLoanTransactionAsync(_lp, new LoanTransactionCreateDto
            {
                LoanId = "l1",
                Description = "Top-up borrowed",
                TransactionType = LoanTransactionType.Borrowed,
                Amount = 10000m
            });

            Assert.Equal(LoanStatus.Active, loan.Status);
            Assert.Equal(30000m, loan.TotalBorrowed);
            Assert.Equal(30000m, loan.TotalPayable);
            Assert.Equal(10000m, loan.RemainingPrincipal);
            Assert.Equal(10000m, loan.RemainingBalance);
        }

        [Fact]
        public async Task DeleteLoanAsync_WithRepaymentHistory_ThrowsBadRequest()
        {
            var mockLoanRepo = new Mock<ILoanRepository>();
            var mockCardSvc = new Mock<ICreditCardService>();
            var svc = new LoanService(mockLoanRepo.Object, mockCardSvc.Object, new LoanCalculationService());

            mockLoanRepo.Setup(r => r.GetLoanByIdAsync(_lp, "l1", "user-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Loan { Id = "l1", UserId = "user-1", TotalBorrowed = 50000m, TotalRepaid = 5000m, Status = LoanStatus.Active });

            await Assert.ThrowsAsync<AppException>(() => svc.DeleteLoanAsync(_lp, "l1"));
        }

        [Fact]
        public async Task RecordLoanTransactionAsync_Settlement_WaivesRemainingClosesLoanAndExcludesFromTotalBorrowed()
        {
            var mockLoanRepo = new Mock<ILoanRepository>();
            var mockCardSvc = new Mock<ICreditCardService>();
            var svc = new LoanService(mockLoanRepo.Object, mockCardSvc.Object, new LoanCalculationService());

            var loan1 = new Loan
            {
                Id = "l1",
                UserId = "user-1",
                TotalBorrowed = 50000m,
                TotalPayable = 50000m,
                TotalRepaid = 35000m,
                RemainingPrincipal = 15000m,
                RemainingBalance = 15000m,
                InterestType = LoanInterestType.None,
                Status = LoanStatus.Active
            };
            var loan2 = new Loan
            {
                Id = "l2",
                UserId = "user-1",
                TotalBorrowed = 20000m,
                TotalPayable = 20000m,
                RemainingPrincipal = 20000m,
                RemainingBalance = 20000m,
                Status = LoanStatus.Active
            };

            mockLoanRepo.Setup(r => r.GetLoanByIdAsync(_lp, "l1", "user-1", It.IsAny<CancellationToken>())).ReturnsAsync(loan1);
            mockLoanRepo.Setup(r => r.CreateLoanTransactionAsync(_lp, It.IsAny<LoanTransaction>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((LoggingProperties _, LoanTransaction tx, CancellationToken _) => tx);
            mockLoanRepo.Setup(r => r.UpdateLoanAsync(_lp, It.IsAny<Loan>(), It.IsAny<CancellationToken>())).ReturnsAsync(loan1);
            mockLoanRepo.Setup(r => r.GetLoansByUserIdAsync(_lp, "user-1", It.IsAny<CancellationToken>())).ReturnsAsync(new List<Loan> { loan1, loan2 });
            mockCardSvc.Setup(c => c.GetCreditCardsAsync(_lp, It.IsAny<CancellationToken>())).ReturnsAsync(new List<CreditCardResponseDto>());

            await svc.RecordLoanTransactionAsync(_lp, new LoanTransactionCreateDto
            {
                LoanId = "l1",
                Description = "Family settlement",
                TransactionType = LoanTransactionType.Repaid,
                PaymentType = LoanPaymentType.Settlement,
                Amount = 10000m
            });

            var dash = await svc.GetLoanDashboardAsync(_lp);

            Assert.Equal(LoanStatus.Closed, loan1.Status);
            Assert.Equal(45000m, loan1.TotalRepaid);
            Assert.Equal(5000m, loan1.WaivedAmount);
            Assert.Equal(0m, loan1.RemainingBalance);
            Assert.Equal(20000m, dash.TotalBorrowed); // Closed/settled loan1 excluded from active TotalBorrowed
            Assert.Equal(20000m, dash.TotalOutstanding);
        }
    }
}
