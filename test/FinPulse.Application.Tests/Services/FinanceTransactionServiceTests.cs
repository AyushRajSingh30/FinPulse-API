using AutoMapper;
using Moq;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.DTOs.ResponseDto;
using FinPulse.Application.Interfaces.Repositories;
using FinPulse.Application.Services;
using FinPulse.Domain.Entities;
using FinPulse.Domain.Enums;
using FinPulse.Domain.Exceptions;
using Xunit;
using ILogger = Serilog.ILogger;
using ILoggerProvider = FinPulse.Application.Interfaces.Services.ILoggerProvider;

namespace FinPulse.Application.Tests.Services
{
    public class FinanceTransactionServiceTests
    {
        private readonly Mock<IFinanceTransactionRepository> _mockTxRepo;
        private readonly Mock<ICreditCardRepository> _mockCardRepo;
        private readonly Mock<IMapper> _mockMapper;
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;
        private readonly FinanceTransactionService _service;
        private readonly LoggingProperties _loggingProps;

        public FinanceTransactionServiceTests()
        {
            _mockTxRepo = new Mock<IFinanceTransactionRepository>();
            _mockCardRepo = new Mock<ICreditCardRepository>();
            _mockMapper = new Mock<IMapper>();
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockLogger = new Mock<ILogger>();

            _mockLoggerProvider.Setup(p => p.GetLogger<FinanceTransactionService>()).Returns(_mockLogger.Object);
            _mockLogger.Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>())).Returns(_mockLogger.Object);

            _service = new FinanceTransactionService(
                _mockTxRepo.Object,
                _mockCardRepo.Object,
                _mockMapper.Object,
                _mockLoggerProvider.Object);

            _loggingProps = new LoggingProperties
            {
                CompanyId = "comp-1",
                UserID = "user-1"
            };
        }

        [Fact]
        public async Task CreateTransactionAsync_WhenAmountIsZeroOrNegative_ThrowsBadRequest()
        {
            var dto = new FinanceTransactionCreateDto { Amount = 0, Category = "Food", TransactionType = FinanceTransactionType.Expense };

            await Assert.ThrowsAsync<AppException>(() => _service.CreateTransactionAsync(_loggingProps, dto));
        }

        [Fact]
        public async Task CreateTransactionAsync_WhenCreditCardPaymentWithoutCardId_ThrowsBadRequest()
        {
            var dto = new FinanceTransactionCreateDto
            {
                Amount = 500,
                Category = "Shopping",
                TransactionType = FinanceTransactionType.Expense,
                PaymentMethod = PaymentMethod.CreditCard,
                CreditCardId = null
            };

            await Assert.ThrowsAsync<AppException>(() => _service.CreateTransactionAsync(_loggingProps, dto));
        }

        [Fact]
        public async Task CreateTransactionAsync_ValidDto_CreatesAndReturnsResponse()
        {
            var dto = new FinanceTransactionCreateDto
            {
                Amount = 250,
                Category = "Food",
                TransactionType = FinanceTransactionType.Expense,
                PaymentMethod = PaymentMethod.UPI
            };
            var entity = new FinanceTransaction { Id = "tx-1", Amount = 250, Category = "Food" };
            var responseDto = new FinanceTransactionResponseDto { Id = "tx-1", Amount = 250, Category = "Food" };

            _mockMapper.Setup(m => m.Map<FinanceTransaction>(dto)).Returns(entity);
            _mockTxRepo.Setup(r => r.CreateTransactionAsync(_loggingProps, entity, It.IsAny<CancellationToken>())).ReturnsAsync(entity);
            _mockMapper.Setup(m => m.Map<FinanceTransactionResponseDto>(entity)).Returns(responseDto);

            var result = await _service.CreateTransactionAsync(_loggingProps, dto);

            Assert.Equal("tx-1", result.Id);
            Assert.Equal(250, result.Amount);
            Assert.Equal("user-1", entity.UserId);
        }

        [Fact]
        public async Task UpdateTransactionAsync_WhenAmountIsNonPositive_ThrowsBadRequest()
        {
            var dto = new FinanceTransactionUpdateDto { Amount = -10, Category = "Food", TransactionType = FinanceTransactionType.Expense };

            await Assert.ThrowsAsync<AppException>(() => _service.UpdateTransactionAsync(_loggingProps, "tx-1", dto));
        }

        [Fact]
        public async Task DeleteTransactionAsync_WhenNotFound_ThrowsNotFound()
        {
            _mockTxRepo.Setup(r => r.DeleteTransactionAsync(_loggingProps, "missing", "user-1", It.IsAny<CancellationToken>())).ReturnsAsync(false);

            await Assert.ThrowsAsync<AppException>(() => _service.DeleteTransactionAsync(_loggingProps, "missing"));
        }
    }
}
