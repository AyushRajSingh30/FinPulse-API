using AutoMapper;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.DTOs.ResponseDto;
using FinPulse.Application.Interfaces.Repositories;
using FinPulse.Application.Interfaces.Services;
using FinPulse.Domain.Common;
using FinPulse.Domain.Entities;
using FinPulse.Domain.Exceptions;

namespace FinPulse.Application.Services
{
    public class CreditCardService : ICreditCardService
    {
        private readonly ICreditCardRepository _creditCardRepository;
        private readonly IFinanceTransactionRepository _transactionRepository;
        private readonly IMapper _mapper;

        public CreditCardService(
            ICreditCardRepository creditCardRepository,
            IFinanceTransactionRepository transactionRepository,
            IMapper mapper)
        {
            _creditCardRepository = creditCardRepository;
            _transactionRepository = transactionRepository;
            _mapper = mapper;
        }

        public async Task<CreditCardResponseDto> CreateCreditCardAsync(
            LoggingProperties loggingProperties,
            CreditCardCreateDto dto,
            CancellationToken cancellationToken = default)
        {
            var card = _mapper.Map<CreditCard>(dto);
            card.UserId = loggingProperties.UserID;
            card.CreatedBy = loggingProperties.UserID;
            card.ModifiedBy = loggingProperties.UserID;
            card.CreatedOn = DateTime.UtcNow;
            card.ModifiedOn = DateTime.UtcNow;

            var created = await _creditCardRepository.CreateCreditCardAsync(loggingProperties, card, cancellationToken);
            return MapToResponseDto(created, 0);
        }

        public async Task<List<CreditCardResponseDto>> GetCreditCardsAsync(
            LoggingProperties loggingProperties,
            CancellationToken cancellationToken = default)
        {
            var cardsTask = _creditCardRepository.GetCreditCardsByUserIdAsync(loggingProperties, loggingProperties.UserID, cancellationToken);
            var outstandingsTask = _transactionRepository.GetAllCreditCardOutstandingsAsync(loggingProperties, loggingProperties.UserID, cancellationToken);
            await Task.WhenAll(cardsTask, outstandingsTask);

            var cards = cardsTask.Result;
            if (cards.Count == 0)
            {
                return new List<CreditCardResponseDto>();
            }

            var outstandingMap = outstandingsTask.Result;
            return cards.Select(card =>
            {
                outstandingMap.TryGetValue(card.Id, out var outstanding);
                return MapToResponseDto(card, outstanding);
            }).ToList();
        }

        public async Task<CreditCardResponseDto> GetCreditCardByIdAsync(
            LoggingProperties loggingProperties,
            string id,
            CancellationToken cancellationToken = default)
        {
            var card = await _creditCardRepository.GetCreditCardByIdAsync(loggingProperties, id, loggingProperties.UserID, cancellationToken);
            if (card == null)
            {
                throw AppException.NotFound(string.Format(AppMessage.CreditCardNotFoundFormat, id));
            }

            var outstanding = await _transactionRepository.GetCreditCardOutstandingAsync(
                loggingProperties, card.Id, loggingProperties.UserID, cancellationToken);
            return MapToResponseDto(card, outstanding);
        }

        public async Task<CreditCardResponseDto> UpdateCreditCardAsync(
            LoggingProperties loggingProperties,
            string id,
            CreditCardUpdateDto dto,
            CancellationToken cancellationToken = default)
        {
            var card = await _creditCardRepository.GetCreditCardByIdAsync(loggingProperties, id, loggingProperties.UserID, cancellationToken);
            if (card == null)
            {
                throw AppException.NotFound(string.Format(AppMessage.CreditCardNotFoundFormat, id));
            }

            card.CardName = dto.CardName;
            card.BankName = dto.BankName;
            card.CreditLimit = dto.CreditLimit;
            card.BillingDate = dto.BillingDate;
            card.DueDate = dto.DueDate;
            card.Color = dto.Color;
            card.IsActive = dto.IsActive;
            card.ModifiedOn = DateTime.UtcNow;
            card.ModifiedBy = loggingProperties.UserID;

            await _creditCardRepository.UpdateCreditCardAsync(loggingProperties, card, cancellationToken);
            var outstanding = await _transactionRepository.GetCreditCardOutstandingAsync(
                loggingProperties, card.Id, loggingProperties.UserID, cancellationToken);
            return MapToResponseDto(card, outstanding);
        }

        public async Task<bool> DeleteCreditCardAsync(
            LoggingProperties loggingProperties,
            string id,
            CancellationToken cancellationToken = default)
        {
            var deleted = await _creditCardRepository.DeleteCreditCardAsync(loggingProperties, id, loggingProperties.UserID, cancellationToken);
            if (!deleted)
            {
                throw AppException.NotFound(string.Format(AppMessage.CreditCardNotFoundFormat, id));
            }
            return true;
        }

        private CreditCardResponseDto MapToResponseDto(CreditCard card, decimal outstanding)
        {
            var available = Math.Max(0, card.CreditLimit - outstanding);
            var utilization = card.CreditLimit > 0 ? Math.Round((outstanding / card.CreditLimit) * 100, 2) : 0;

            var dto = _mapper.Map<CreditCardResponseDto>(card);
            dto.CurrentOutstanding = outstanding;
            dto.AvailableLimit = available;
            dto.UtilizationPercentage = utilization;
            return dto;
        }
    }
}
