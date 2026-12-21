using Moq;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.ResponseDto;
using FinPulse.Application.Interfaces.Repositories;
using FinPulse.Application.Interfaces.Services;
using FinPulse.Application.Services;
using FinPulse.Application.Services.Calculations;
using FinPulse.Domain.Entities;
using FinPulse.Domain.Enums;
using FinPulse.Domain.Exceptions;

namespace FinPulse.Application.Tests.Services
{
    public class OverviewServiceTests
    {
        private readonly LoggingProperties _lp = new() { UserID = "user-1", CompanyId = "comp-1" };

        [Fact]
        public async Task GetOverviewDashboardAsync_EmptyUserId_ThrowsUnauthorized()
        {
            var svc = CreateService(out _, out _, out _, out _);
            var emptyLp = new LoggingProperties { UserID = string.Empty };

            var ex = await Assert.ThrowsAsync<AppException>(() => svc.GetOverviewDashboardAsync(emptyLp));
            Assert.Equal(401, ex.StatusCode);
        }

        [Fact]
        public async Task GetOverviewDashboardAsync_AggregatesNetWorthAndAutoCapturesSnapshot()
        {
            var svc = CreateService(
                out var mockAnalytics,
                out var mockSnapshots,
                out var mockLoans,
                out var mockWealth);

            mockAnalytics.Setup(r => r.GetPeriodTotalsAsync(_lp, "user-1", It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((100000m, 40000m, 20000m, 0m));
            mockAnalytics.Setup(r => r.GetMonthlyTrendAsync(_lp, "user-1", It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<MonthTrendItem>());

            mockLoans.Setup(s => s.GetLoanDashboardAsync(_lp, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new LoanDashboardDto
                {
                    CreditCardOutstanding = 10000m,
                    Loans = new List<LoanResponseDto>
                    {
                        new() { Id = "l1", RemainingBalance = 50000m, Status = LoanStatus.Active, DueDate = DateTime.UtcNow.AddDays(5) }
                    }
                });

            mockWealth.Setup(s => s.GetWealthDashboardAsync(_lp, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new WealthDashboardDto
                {
                    Investments = new List<InvestmentResponseDto>
                    {
                        new()
                        {
                            Id = "i1",
                            AssetType = AssetType.FixedDeposit,
                            CurrentValue = 200000m,
                            IsVerifiedBalance = true,
                            Status = InvestmentStatus.Active,
                            MaturityDate = DateTime.UtcNow.AddDays(15)
                        }
                    },
                    Goals = new List<FinancialGoalResponseDto>(),
                    AssetAllocation = new List<AssetAllocationItem>()
                });

            mockSnapshots.Setup(r => r.GetSnapshotsByUserIdAsync(_lp, "user-1", 12, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<NetWorthSnapshot>());
            mockSnapshots.Setup(r => r.UpsertMonthlySnapshotAsync(_lp, It.IsAny<NetWorthSnapshot>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((LoggingProperties _, NetWorthSnapshot s, CancellationToken _) => s);

            var result = await svc.GetOverviewDashboardAsync(_lp);

            Assert.Equal(200000m, result.TotalAssets);
            Assert.Equal(60000m, result.TotalLiabilities);
            Assert.Equal(140000m, result.NetWorth);
            Assert.Equal(100000m, result.MonthlyIncome);
            Assert.Equal(40000m, result.MonthlyExpenses);
            Assert.Equal(60000m, result.MonthlySavings);
            Assert.Single(result.UpcomingLoanPayments);
            Assert.Single(result.UpcomingMaturities);
            Assert.Single(result.NetWorthHistory);
            mockSnapshots.Verify(r => r.UpsertMonthlySnapshotAsync(_lp, It.IsAny<NetWorthSnapshot>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CaptureNetWorthSnapshotAsync_UpsertsAndReturnsDto()
        {
            var svc = CreateService(
                out var mockAnalytics,
                out var mockSnapshots,
                out var mockLoans,
                out var mockWealth);

            mockAnalytics.Setup(r => r.GetPeriodTotalsAsync(_lp, "user-1", It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((50000m, 20000m, 0m, 0m));
            mockAnalytics.Setup(r => r.GetMonthlyTrendAsync(_lp, "user-1", It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<MonthTrendItem>());
            mockLoans.Setup(s => s.GetLoanDashboardAsync(_lp, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new LoanDashboardDto { CreditCardOutstanding = 0m, Loans = new List<LoanResponseDto>() });
            mockWealth.Setup(s => s.GetWealthDashboardAsync(_lp, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new WealthDashboardDto { Investments = new List<InvestmentResponseDto>() });
            mockSnapshots.Setup(r => r.GetSnapshotsByUserIdAsync(_lp, "user-1", 12, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<NetWorthSnapshot>());
            mockSnapshots.Setup(r => r.UpsertMonthlySnapshotAsync(_lp, It.IsAny<NetWorthSnapshot>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((LoggingProperties _, NetWorthSnapshot s, CancellationToken _) => s);

            var snap = await svc.CaptureNetWorthSnapshotAsync(_lp);

            Assert.Equal(DateTime.UtcNow.Year, snap.Year);
            Assert.Equal(DateTime.UtcNow.Month, snap.Month);
            Assert.Equal(0m, snap.NetWorth);
        }

        private static OverviewService CreateService(
            out Mock<IFinanceAnalyticsRepository> mockAnalytics,
            out Mock<INetWorthSnapshotRepository> mockSnapshots,
            out Mock<ILoanService> mockLoans,
            out Mock<IWealthService> mockWealth)
        {
            mockAnalytics = new Mock<IFinanceAnalyticsRepository>();
            mockSnapshots = new Mock<INetWorthSnapshotRepository>();
            mockLoans = new Mock<ILoanService>();
            mockWealth = new Mock<IWealthService>();

            return new OverviewService(
                mockAnalytics.Object,
                mockSnapshots.Object,
                mockLoans.Object,
                mockWealth.Object,
                new NetWorthCalculationService());
        }
    }
}
