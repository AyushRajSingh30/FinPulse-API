using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using FinPulse.Api.Controllers;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.DTOs.ResponseDto;
using FinPulse.Application.Interfaces.Services;
using FinPulse.Domain.Enums;
using FinPulse.Domain.Exceptions;
using ILogger = Serilog.ILogger;
using ILoggerProvider = FinPulse.Application.Interfaces.Services.ILoggerProvider;

namespace FinPulse.Api.Tests.Controller
{
    public class FinPulseControllersTests
    {
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;

        public FinPulseControllersTests()
        {
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockLogger = new Mock<ILogger>();
            _mockLogger.Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>()))
                .Returns(_mockLogger.Object);
            _mockLoggerProvider.Setup(p => p.GetLogger<OverviewController>()).Returns(_mockLogger.Object);
            _mockLoggerProvider.Setup(p => p.GetLogger<LoansController>()).Returns(_mockLogger.Object);
            _mockLoggerProvider.Setup(p => p.GetLogger<WealthController>()).Returns(_mockLogger.Object);
            _mockLoggerProvider.Setup(p => p.GetLogger<FinanceTransactionsController>()).Returns(_mockLogger.Object);
            _mockLoggerProvider.Setup(p => p.GetLogger<FinanceAnalyticsController>()).Returns(_mockLogger.Object);
            _mockLoggerProvider.Setup(p => p.GetLogger<FinanceBudgetsController>()).Returns(_mockLogger.Object);
            _mockLoggerProvider.Setup(p => p.GetLogger<FinanceCategoriesController>()).Returns(_mockLogger.Object);
            _mockLoggerProvider.Setup(p => p.GetLogger<FinanceCreditCardsController>()).Returns(_mockLogger.Object);
            _mockLoggerProvider.Setup(p => p.GetLogger<FinanceRecurringController>()).Returns(_mockLogger.Object);
        }

        private static T WithUserContext<T>(T controller) where T : ControllerBase
        {
            var httpContext = new DefaultHttpContext();
            httpContext.Items["User"] = new AuthUserDto
            {
                UserId = "user-1",
                CompanyId = "comp-1",
                Role = UserRole.IndividualUser
            };
            controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
            return controller;
        }

        [Fact]
        public async Task OverviewController_GetAndCapture_ReturnExpectedStatusCodes()
        {
            var mockSvc = new Mock<IOverviewService>();
            mockSvc.Setup(s => s.GetOverviewDashboardAsync(It.IsAny<LoggingProperties>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OverviewDashboardDto { NetWorth = 500000m });
            mockSvc.Setup(s => s.CaptureNetWorthSnapshotAsync(It.IsAny<LoggingProperties>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new NetWorthSnapshotDto { NetWorth = 500000m });

            var controller = WithUserContext(new OverviewController(_mockLoggerProvider.Object, mockSvc.Object));

            var getRes = Assert.IsType<ObjectResult>(await controller.GetDashboard(CancellationToken.None));
            var postRes = Assert.IsType<ObjectResult>(await controller.CaptureSnapshot(CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.OK, getRes.StatusCode);
            Assert.Equal((int)HttpStatusCode.Created, postRes.StatusCode);
        }

        [Fact]
        public async Task LoansController_CreateAndErrorMapping_WorkAsExpected()
        {
            var mockSvc = new Mock<ILoanService>();
            mockSvc.Setup(s => s.CreateLoanAsync(It.IsAny<LoggingProperties>(), It.IsAny<LoanCreateDto>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new LoanResponseDto { Id = "l1" });
            mockSvc.Setup(s => s.DeleteLoanAsync(It.IsAny<LoggingProperties>(), "missing", It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.NotFound("Loan not found"));

            var controller = WithUserContext(new LoansController(_mockLoggerProvider.Object, mockSvc.Object));

            var created = Assert.IsType<ObjectResult>(await controller.CreateLoan(new LoanCreateDto { LoanName = "Bike", Lender = "HDFC", OriginalPrincipal = 100000m }, CancellationToken.None));
            var notFound = Assert.IsType<ObjectResult>(await controller.DeleteLoan("missing", CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.Created, created.StatusCode);
            Assert.Equal((int)HttpStatusCode.NotFound, notFound.StatusCode);
        }

        [Fact]
        public async Task WealthController_GetDashboardAndCreateGoal_ReturnExpectedStatusCodes()
        {
            var mockSvc = new Mock<IWealthService>();
            mockSvc.Setup(s => s.GetWealthDashboardAsync(It.IsAny<LoggingProperties>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new WealthDashboardDto());
            mockSvc.Setup(s => s.CreateGoalAsync(It.IsAny<LoggingProperties>(), It.IsAny<FinancialGoalCreateDto>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FinancialGoalResponseDto { Id = "g1" });

            var controller = WithUserContext(new WealthController(_mockLoggerProvider.Object, mockSvc.Object));

            var dash = Assert.IsType<ObjectResult>(await controller.GetDashboard(CancellationToken.None));
            var goal = Assert.IsType<ObjectResult>(await controller.CreateGoal(new FinancialGoalCreateDto { GoalName = "Emergency", TargetAmount = 100000m }, CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.OK, dash.StatusCode);
            Assert.Equal((int)HttpStatusCode.Created, goal.StatusCode);
        }

        [Fact]
        public async Task FinanceControllers_SmokeEndpoints_ReturnSuccess()
        {
            var mockTxSvc = new Mock<IFinanceTransactionService>();
            mockTxSvc.Setup(s => s.CreateTransactionAsync(It.IsAny<LoggingProperties>(), It.IsAny<FinanceTransactionCreateDto>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FinanceTransactionResponseDto { Id = "t1" });
            mockTxSvc.Setup(s => s.ExportTransactionsCsvAsync(It.IsAny<LoggingProperties>(), null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new byte[] { 1, 2, 3 });

            var txCtrl = WithUserContext(new FinanceTransactionsController(_mockLoggerProvider.Object, mockTxSvc.Object));
            var txCreate = Assert.IsType<ObjectResult>(await txCtrl.CreateTransaction(new FinanceTransactionCreateDto { Amount = 100m, Category = "Food" }, CancellationToken.None));
            var csv = Assert.IsType<FileContentResult>(await txCtrl.ExportTransactions(null, null, CancellationToken.None));
            Assert.Equal((int)HttpStatusCode.Created, txCreate.StatusCode);
            Assert.Equal("text/csv", csv.ContentType);

            var mockAnalytics = new Mock<IFinanceAnalyticsService>();
            mockAnalytics.Setup(s => s.GetDashboardAsync(It.IsAny<LoggingProperties>(), null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FinanceDashboardDto());
            var analyticsCtrl = WithUserContext(new FinanceAnalyticsController(_mockLoggerProvider.Object, mockAnalytics.Object));
            var analyticsRes = Assert.IsType<ObjectResult>(await analyticsCtrl.GetDashboard(null, null, CancellationToken.None));
            Assert.Equal((int)HttpStatusCode.OK, analyticsRes.StatusCode);

            var mockBudgets = new Mock<IFinanceBudgetService>();
            mockBudgets.Setup(s => s.GetBudgetsAsync(It.IsAny<LoggingProperties>(), null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<FinanceBudgetStatusDto>());
            var budgetCtrl = WithUserContext(new FinanceBudgetsController(_mockLoggerProvider.Object, mockBudgets.Object));
            var budgetRes = Assert.IsType<ObjectResult>(await budgetCtrl.GetBudgets(null, null, CancellationToken.None));
            Assert.Equal((int)HttpStatusCode.OK, budgetRes.StatusCode);

            var mockCats = new Mock<IFinanceCategoryService>();
            mockCats.Setup(s => s.GetCategoriesAsync(It.IsAny<LoggingProperties>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<FinanceCategoryResponseDto>());
            var catCtrl = WithUserContext(new FinanceCategoriesController(_mockLoggerProvider.Object, mockCats.Object));
            var catRes = Assert.IsType<ObjectResult>(await catCtrl.GetCategories(CancellationToken.None));
            Assert.Equal((int)HttpStatusCode.OK, catRes.StatusCode);

            var mockCards = new Mock<ICreditCardService>();
            mockCards.Setup(s => s.GetCreditCardsAsync(It.IsAny<LoggingProperties>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<CreditCardResponseDto>());
            var cardCtrl = WithUserContext(new FinanceCreditCardsController(_mockLoggerProvider.Object, mockCards.Object));
            var cardRes = Assert.IsType<ObjectResult>(await cardCtrl.GetCreditCards(CancellationToken.None));
            Assert.Equal((int)HttpStatusCode.OK, cardRes.StatusCode);

            var mockRec = new Mock<IRecurringTransactionService>();
            mockRec.Setup(s => s.GetRecurringTransactionsAsync(It.IsAny<LoggingProperties>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<RecurringTransactionResponseDto>());
            var recCtrl = WithUserContext(new FinanceRecurringController(_mockLoggerProvider.Object, mockRec.Object));
            var recRes = Assert.IsType<ObjectResult>(await recCtrl.GetRecurringTransactions(CancellationToken.None));
            Assert.Equal((int)HttpStatusCode.OK, recRes.StatusCode);
        }
    }
}
