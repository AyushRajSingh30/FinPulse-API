using AutoMapper;
using Moq;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.ResponseDto;
using FinPulse.Application.Interfaces.Repositories;
using FinPulse.Application.Interfaces.Services;
using FinPulse.Application.Services;
using FinPulse.Domain.Enums;
using FinPulse.Domain.Exceptions;
using Xunit;

namespace FinPulse.Application.Tests.Services
{
    public class FinanceAnalyticsServiceTests
    {
        private readonly Mock<IFinanceAnalyticsRepository> _mockAnalyticsRepo;
        private readonly Mock<IFinanceTransactionRepository> _mockTxRepo;
        private readonly Mock<ICreditCardService> _mockCardService;
        private readonly Mock<IFinanceBudgetService> _mockBudgetService;
        private readonly Mock<IMapper> _mockMapper;
        private readonly FinanceAnalyticsService _service;
        private readonly LoggingProperties _loggingProps;

        public FinanceAnalyticsServiceTests()
        {
            _mockAnalyticsRepo = new Mock<IFinanceAnalyticsRepository>();
            _mockTxRepo = new Mock<IFinanceTransactionRepository>();
            _mockCardService = new Mock<ICreditCardService>();
            _mockBudgetService = new Mock<IFinanceBudgetService>();
            _mockMapper = new Mock<IMapper>();

            _service = new FinanceAnalyticsService(
                _mockAnalyticsRepo.Object,
                _mockTxRepo.Object,
                _mockCardService.Object,
                _mockBudgetService.Object,
                _mockMapper.Object);

            _loggingProps = new LoggingProperties { UserID = "user-1", CompanyId = "comp-1" };
        }

        [Theory]
        [InlineData(0, 2026)]
        [InlineData(13, 2026)]
        public async Task GetMonthlySummaryAsync_InvalidMonth_ThrowsBadRequest(int month, int year)
        {
            await Assert.ThrowsAsync<AppException>(() => _service.GetMonthlySummaryAsync(_loggingProps, month, year));
        }

        [Fact]
        public async Task GetMonthlySummaryAsync_ValidInputs_ComputesTotalsAndComparison()
        {
            _mockAnalyticsRepo
                .SetupSequence(r => r.GetPeriodTotalsAsync(_loggingProps, "user-1", It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((10000m, 4000m, 2000m, 500m))
                .ReturnsAsync((9000m, 2000m, 1000m, 0m));

            _mockAnalyticsRepo
                .Setup(r => r.GetCategoryBreakdownAsync(_loggingProps, "user-1", It.IsAny<DateTime>(), It.IsAny<DateTime>(), FinanceTransactionType.Expense, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<CategorySummaryItem>());

            _mockAnalyticsRepo
                .Setup(r => r.GetPaymentMethodBreakdownAsync(_loggingProps, "user-1", It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<PaymentMethodSummaryItem>());

            _mockAnalyticsRepo
                .Setup(r => r.GetDailyTrendAsync(_loggingProps, "user-1", It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<DailyTrendItem>());

            var result = await _service.GetMonthlySummaryAsync(_loggingProps, 3, 2026);

            Assert.Equal("March", result.MonthName);
            Assert.Equal(10000m, result.TotalIncome);
            Assert.Equal(4000m, result.TotalExpenses);
            Assert.Equal(4000m, result.NetRemaining);
            Assert.Equal(2000m, result.Comparison.ExpenseDifference);
            Assert.Equal(100m, result.Comparison.PercentageChange);
        }
    }
}
