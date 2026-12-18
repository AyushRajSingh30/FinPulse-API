using System.Diagnostics;
using System.Text;
using AutoMapper;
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

    public class FinanceTransactionService : IFinanceTransactionService
    {
        private readonly IFinanceTransactionRepository _transactionRepository;
        private readonly ICreditCardRepository _creditCardRepository;
        private readonly IMapper _mapper;
        private readonly ILogger _logger;

        public FinanceTransactionService(
            IFinanceTransactionRepository transactionRepository,
            ICreditCardRepository creditCardRepository,
            IMapper mapper,
            ILoggerProvider loggerProvider)
        {
            _transactionRepository = transactionRepository;
            _creditCardRepository = creditCardRepository;
            _mapper = mapper;
            _logger = loggerProvider.GetLogger<FinanceTransactionService>();
        }

        public async Task<FinanceTransactionResponseDto> CreateTransactionAsync(
            LoggingProperties loggingProperties,
            FinanceTransactionCreateDto dto,
            CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(CreateTransactionAsync), watch.ElapsedMilliseconds);

                var userId = EnsureUserId(loggingProperties);
                ValidateAmount(dto.Amount);

                var creditCardName = await ValidateAndResolveCreditCardAsync(
                    loggingProperties, dto.PaymentMethod, dto.CreditCardId, userId, cancellationToken);

                var tx = _mapper.Map<FinanceTransaction>(dto);
                tx.UserId = userId;
                tx.CreatedBy = userId;
                tx.ModifiedBy = userId;
                tx.CreatedOn = DateTime.UtcNow;
                tx.ModifiedOn = DateTime.UtcNow;
                tx.TransactionDate = dto.TransactionDate ?? DateTime.UtcNow;

                var created = await _transactionRepository.CreateTransactionAsync(loggingProperties, tx, cancellationToken);
                var response = _mapper.Map<FinanceTransactionResponseDto>(created);
                response.CreditCardName = creditCardName;
                return response;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(CreateTransactionAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<FinanceTransactionResponseDto> GetTransactionByIdAsync(
            LoggingProperties loggingProperties,
            string id,
            CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            var tx = await _transactionRepository.GetTransactionByIdAsync(loggingProperties, id, userId, cancellationToken);
            if (tx == null)
            {
                throw AppException.NotFound(string.Format(AppMessage.TransactionNotFoundFormat, id));
            }

            var response = _mapper.Map<FinanceTransactionResponseDto>(tx);
            if (!string.IsNullOrWhiteSpace(tx.CreditCardId))
            {
                var card = await _creditCardRepository.GetCreditCardByIdAsync(loggingProperties, tx.CreditCardId, userId, cancellationToken);
                if (card != null)
                {
                    response.CreditCardName = $"{card.BankName} - {card.CardName}";
                }
            }
            return response;
        }

        public async Task<FinanceTransactionsPagedDto> GetTransactionsPagedAsync(
            LoggingProperties loggingProperties,
            FinanceTransactionFilterDto filter,
            CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);

            var pagedTask = _transactionRepository.GetTransactionsPagedAsync(loggingProperties, userId, filter, cancellationToken);
            var cardsTask = _creditCardRepository.GetCreditCardsByUserIdAsync(loggingProperties, userId, cancellationToken);
            await Task.WhenAll(pagedTask, cardsTask);

            var (items, totalCount) = pagedTask.Result;
            var cardMap = cardsTask.Result.ToDictionary(c => c.Id, c => $"{c.BankName} - {c.CardName}");

            var dtos = items.Select(tx =>
            {
                var dto = _mapper.Map<FinanceTransactionResponseDto>(tx);
                if (!string.IsNullOrWhiteSpace(tx.CreditCardId) && cardMap.TryGetValue(tx.CreditCardId, out var name))
                {
                    dto.CreditCardName = name;
                }
                return dto;
            }).ToList();

            return new FinanceTransactionsPagedDto
            {
                Items = dtos,
                TotalCount = totalCount,
                PageNumber = filter.PageNumber,
                PageSize = filter.PageSize
            };
        }

        public async Task<FinanceTransactionResponseDto> UpdateTransactionAsync(
            LoggingProperties loggingProperties,
            string id,
            FinanceTransactionUpdateDto dto,
            CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            ValidateAmount(dto.Amount);

            var existing = await _transactionRepository.GetTransactionByIdAsync(loggingProperties, id, userId, cancellationToken);
            if (existing == null)
            {
                throw AppException.NotFound(string.Format(AppMessage.TransactionNotFoundFormat, id));
            }

            var creditCardName = await ValidateAndResolveCreditCardAsync(
                loggingProperties, dto.PaymentMethod, dto.CreditCardId, userId, cancellationToken);

            existing.Amount = dto.Amount;
            existing.TransactionType = dto.TransactionType;
            existing.Category = dto.Category;
            existing.SubCategory = dto.SubCategory;
            existing.PaymentMethod = dto.PaymentMethod;
            existing.CreditCardId = dto.CreditCardId;
            existing.Description = dto.Description;
            if (dto.TransactionDate.HasValue)
            {
                existing.TransactionDate = dto.TransactionDate.Value;
            }
            existing.ModifiedOn = DateTime.UtcNow;
            existing.ModifiedBy = userId;

            var updated = await _transactionRepository.UpdateTransactionAsync(loggingProperties, existing, cancellationToken);
            var response = _mapper.Map<FinanceTransactionResponseDto>(updated);
            response.CreditCardName = creditCardName;
            return response;
        }

        public async Task<bool> DeleteTransactionAsync(
            LoggingProperties loggingProperties,
            string id,
            CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            var deleted = await _transactionRepository.DeleteTransactionAsync(loggingProperties, id, userId, cancellationToken);
            if (!deleted)
            {
                throw AppException.NotFound(string.Format(AppMessage.TransactionNotFoundFormat, id));
            }
            return true;
        }

        public async Task<byte[]> ExportTransactionsCsvAsync(
            LoggingProperties loggingProperties,
            DateTime? startDate,
            DateTime? endDate,
            CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            var start = startDate ?? new DateTime(DateTime.UtcNow.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var end = endDate ?? DateTime.UtcNow;

            var transactions = await _transactionRepository.GetAllTransactionsForExportAsync(loggingProperties, userId, start, end, cancellationToken);

            var sb = new StringBuilder();
            sb.AppendLine("Transaction ID,Date,Type,Category,SubCategory,Amount (INR),Payment Method,Description");

            foreach (var tx in transactions)
            {
                var line = $"\"{tx.Id}\",\"{tx.TransactionDate:yyyy-MM-dd HH:mm}\",\"{tx.TransactionType}\",\"{tx.Category}\",\"{tx.SubCategory ?? ""}\",{tx.Amount:F2},\"{tx.PaymentMethod}\",\"{tx.Description.Replace("\"", "\"\"")}\"";
                sb.AppendLine(line);
            }

            return Encoding.UTF8.GetBytes(sb.ToString());
        }

        private static string EnsureUserId(LoggingProperties loggingProperties)
        {
            if (string.IsNullOrWhiteSpace(loggingProperties.UserID))
            {
                throw AppException.Unauthorized(AppMessage.UserIdentityRequired);
            }
            return loggingProperties.UserID;
        }

        private static void ValidateAmount(decimal amount)
        {
            if (amount <= 0)
            {
                throw AppException.BadRequest(AppMessage.AmountMustBePositive);
            }
        }

        private async Task<string?> ValidateAndResolveCreditCardAsync(
            LoggingProperties loggingProperties,
            PaymentMethod paymentMethod,
            string? creditCardId,
            string userId,
            CancellationToken cancellationToken)
        {
            if (paymentMethod == PaymentMethod.CreditCard && string.IsNullOrWhiteSpace(creditCardId))
            {
                throw AppException.BadRequest(AppMessage.CreditCardRequiredForPaymentMethod);
            }

            if (string.IsNullOrWhiteSpace(creditCardId))
            {
                return null;
            }

            var card = await _creditCardRepository.GetCreditCardByIdAsync(loggingProperties, creditCardId, userId, cancellationToken);
            if (card == null)
            {
                throw AppException.NotFound(AppMessage.SelectedCreditCardNotFound);
            }

            return $"{card.BankName} - {card.CardName}";
        }
    }
}
