using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.Interfaces.Repositories;
using FinPulse.Application.Mapper;
using FinPulse.Application.Services;
using FinPulse.Domain.Entities;
using FinPulse.Domain.Enums;
using FinPulse.Domain.Exceptions;

namespace FinPulse.Application.Tests.Services
{
    public class FinanceManagementServicesTests
    {
        private readonly LoggingProperties _lp = new() { UserID = "user-1", CompanyId = "comp-1" };
        private readonly IMapper _mapper;

        public FinanceManagementServicesTests()
        {
            var config = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>(), NullLoggerFactory.Instance);
            _mapper = config.CreateMapper();
        }

        [Fact]
        public async Task CreditCardService_GetCreditCardsAsync_ComputesUtilizationAndAvailableLimit()
        {
            var mockCardRepo = new Mock<ICreditCardRepository>();
            var mockTxRepo = new Mock<IFinanceTransactionRepository>();
            var svc = new CreditCardService(mockCardRepo.Object, mockTxRepo.Object, _mapper);

            mockCardRepo.Setup(r => r.GetCreditCardsByUserIdAsync(_lp, "user-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<CreditCard>
                {
                    new() { Id = "c1", UserId = "user-1", CardName = "Millennia", BankName = "HDFC", CreditLimit = 100000m, IsActive = true }
                });
            mockTxRepo.Setup(r => r.GetAllCreditCardOutstandingsAsync(_lp, "user-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<string, decimal> { { "c1", 25000m } });

            var cards = await svc.GetCreditCardsAsync(_lp);

            var card = Assert.Single(cards);
            Assert.Equal(25000m, card.CurrentOutstanding);
            Assert.Equal(75000m, card.AvailableLimit);
            Assert.Equal(25m, card.UtilizationPercentage);
        }

        [Fact]
        public async Task CreditCardService_GetCreditCardByIdAsync_NotFound_ThrowsNotFound()
        {
            var mockCardRepo = new Mock<ICreditCardRepository>();
            var mockTxRepo = new Mock<IFinanceTransactionRepository>();
            var svc = new CreditCardService(mockCardRepo.Object, mockTxRepo.Object, _mapper);

            mockCardRepo.Setup(r => r.GetCreditCardByIdAsync(_lp, "missing", "user-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync((CreditCard?)null);

            var ex = await Assert.ThrowsAsync<AppException>(() => svc.GetCreditCardByIdAsync(_lp, "missing"));
            Assert.Equal(404, ex.StatusCode);
        }

        [Fact]
        public async Task FinanceBudgetService_GetBudgetsAsync_UsesBatchQueryAndCalculatesUtilization()
        {
            var mockBudgetRepo = new Mock<IFinanceBudgetRepository>();
            var mockTxRepo = new Mock<IFinanceTransactionRepository>();
            var svc = new FinanceBudgetService(mockBudgetRepo.Object, mockTxRepo.Object, _mapper);

            mockBudgetRepo.Setup(r => r.GetBudgetsAsync(_lp, "user-1", 5, 2026, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<FinanceBudget>
                {
                    new() { Id = "b1", Category = "Food", MonthlyLimit = 10000m, Month = 5, Year = 2026 },
                    new() { Id = "b2", Category = "Travel", MonthlyLimit = 5000m, Month = 5, Year = 2026 }
                });
            mockTxRepo.Setup(r => r.GetCategorySpentsBatchAsync(_lp, "user-1", It.IsAny<IEnumerable<string>>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<string, decimal> { { "Food", 12000m } });

            var result = await svc.GetBudgetsAsync(_lp, 5, 2026);

            Assert.Equal(2, result.Count);
            Assert.True(result[0].IsExceeded);
            Assert.Equal(120m, result[0].UtilizationPercentage);
            Assert.Equal(0m, result[1].CurrentSpent);
            mockTxRepo.Verify(r => r.GetCategorySpentsBatchAsync(_lp, "user-1", It.IsAny<IEnumerable<string>>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task FinanceBudgetService_InvalidMonth_ThrowsBadRequest()
        {
            var svc = new FinanceBudgetService(new Mock<IFinanceBudgetRepository>().Object, new Mock<IFinanceTransactionRepository>().Object, _mapper);

            var ex = await Assert.ThrowsAsync<AppException>(() => svc.GetBudgetsAsync(_lp, 13, 2026));
            Assert.Equal(400, ex.StatusCode);
        }

        [Fact]
        public async Task FinanceCategoryService_CreateAndDeleteMissing_BehavesCorrectly()
        {
            var mockCatRepo = new Mock<IFinanceCategoryRepository>();
            var svc = new FinanceCategoryService(mockCatRepo.Object, _mapper);

            mockCatRepo.Setup(r => r.CreateCategoryAsync(_lp, It.IsAny<FinanceCategory>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((LoggingProperties _, FinanceCategory c, CancellationToken _) => { c.Id = "cat-1"; return c; });
            mockCatRepo.Setup(r => r.DeleteCategoryAsync(_lp, "cat-missing", "user-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            var created = await svc.CreateCategoryAsync(_lp, new FinanceCategoryCreateDto
            {
                Name = "Pet Care",
                Type = FinanceTransactionType.Expense,
                Group = "Lifestyle"
            });

            Assert.Equal("cat-1", created.Id);
            Assert.True(created.IsCustom);
            var ex = await Assert.ThrowsAsync<AppException>(() => svc.DeleteCategoryAsync(_lp, "cat-missing"));
            Assert.Equal(404, ex.StatusCode);
        }

        [Fact]
        public async Task RecurringTransactionService_NonPositiveAmount_ThrowsBadRequest()
        {
            var svc = new RecurringTransactionService(new Mock<IRecurringTransactionRepository>().Object, _mapper);

            var ex = await Assert.ThrowsAsync<AppException>(() => svc.CreateRecurringTransactionAsync(_lp, new RecurringTransactionCreateDto
            {
                Amount = 0m,
                Category = "Rent",
                TransactionType = FinanceTransactionType.Expense,
                Frequency = RecurringFrequency.Monthly
            }));

            Assert.Equal(400, ex.StatusCode);
        }
    }
}
