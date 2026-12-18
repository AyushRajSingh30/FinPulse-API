using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.DTOs.ResponseDto;

namespace FinPulse.Application.Interfaces.Services
{
    public interface ICreditCardService
    {
        Task<CreditCardResponseDto> CreateCreditCardAsync(LoggingProperties loggingProperties, CreditCardCreateDto dto, CancellationToken cancellationToken = default);
        Task<List<CreditCardResponseDto>> GetCreditCardsAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default);
        Task<CreditCardResponseDto> GetCreditCardByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
        Task<CreditCardResponseDto> UpdateCreditCardAsync(LoggingProperties loggingProperties, string id, CreditCardUpdateDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteCreditCardAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
    }
}
