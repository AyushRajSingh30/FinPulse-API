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
    public class RecurringTransactionService : IRecurringTransactionService
    {
        private readonly IRecurringTransactionRepository _recurringRepository;
        private readonly IMapper _mapper;

        public RecurringTransactionService(IRecurringTransactionRepository recurringRepository, IMapper mapper)
        {
            _recurringRepository = recurringRepository;
            _mapper = mapper;
        }

        public async Task<List<RecurringTransactionResponseDto>> GetRecurringTransactionsAsync(
            LoggingProperties loggingProperties,
            CancellationToken cancellationToken = default)
        {
            var items = await _recurringRepository.GetRecurringAsync(loggingProperties, loggingProperties.UserID, cancellationToken);
            return _mapper.Map<List<RecurringTransactionResponseDto>>(items);
        }

        public async Task<RecurringTransactionResponseDto> CreateRecurringTransactionAsync(
            LoggingProperties loggingProperties,
            RecurringTransactionCreateDto dto,
            CancellationToken cancellationToken = default)
        {
            if (dto.Amount <= 0)
            {
                throw AppException.BadRequest(AppMessage.AmountMustBePositive);
            }

            var rec = _mapper.Map<RecurringTransaction>(dto);
            rec.UserId = loggingProperties.UserID;
            rec.CreatedBy = loggingProperties.UserID;
            rec.ModifiedBy = loggingProperties.UserID;
            rec.CreatedOn = DateTime.UtcNow;
            rec.ModifiedOn = DateTime.UtcNow;

            var created = await _recurringRepository.CreateRecurringAsync(loggingProperties, rec, cancellationToken);
            return _mapper.Map<RecurringTransactionResponseDto>(created);
        }

        public async Task<bool> DeleteRecurringTransactionAsync(
            LoggingProperties loggingProperties,
            string id,
            CancellationToken cancellationToken = default)
        {
            var deleted = await _recurringRepository.DeleteRecurringAsync(loggingProperties, id, loggingProperties.UserID, cancellationToken);
            if (!deleted)
            {
                throw AppException.NotFound(string.Format(AppMessage.RecurringTransactionNotFoundFormat, id));
            }
            return true;
        }
    }
}
