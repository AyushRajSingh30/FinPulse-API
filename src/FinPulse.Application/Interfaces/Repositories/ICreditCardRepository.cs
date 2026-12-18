using FinPulse.Application.DTOs.Common;
using FinPulse.Domain.Entities;

namespace FinPulse.Application.Interfaces.Repositories
{
    public interface ICreditCardRepository
    {
        Task<CreditCard> CreateCreditCardAsync(LoggingProperties loggingProperties, CreditCard card, CancellationToken cancellationToken = default);
        Task<CreditCard?> GetCreditCardByIdAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);
        Task<List<CreditCard>> GetCreditCardsByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);
        Task<CreditCard?> UpdateCreditCardAsync(LoggingProperties loggingProperties, CreditCard card, CancellationToken cancellationToken = default);
        Task<bool> DeleteCreditCardAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);
    }
}
