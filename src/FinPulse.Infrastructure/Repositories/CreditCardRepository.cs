using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.Interfaces.Repositories;
using FinPulse.Application.Interfaces.Services;
using FinPulse.Application.Logging;
using FinPulse.Domain.Common;
using FinPulse.Domain.Entities;

namespace FinPulse.Infrastructure.Repositories
{
    using ILogger = Serilog.ILogger;

    public class CreditCardRepository : BaseRepository<CreditCard>, ICreditCardRepository
    {
        public override string DbCollectionName => Constants.Collection.CreditCards;
        private readonly ILogger _logger;

        public CreditCardRepository(ILoggerProvider logger, IConfiguration configuration, IMongoClient client)
            : base(configuration, client)
        {
            _logger = logger.GetLogger<CreditCardRepository>();
            DefineIndexes();
        }

        protected override void DefineIndexes()
        {
            try
            {
                var cardIndexKeys = Builders<CreditCard>.IndexKeys;
                Collection.Indexes.CreateOne(new CreateIndexModel<CreditCard>(
                    cardIndexKeys.Combine(
                        cardIndexKeys.Ascending(c => c.UserId),
                        cardIndexKeys.Ascending(c => c.IsActive)),
                    new CreateIndexOptions { Name = "idx_card_user_active" }));
            }
            catch
            {
                // Ignore if index creation fails or index already exists
            }
        }

        public async Task<CreditCard> CreateCreditCardAsync(LoggingProperties loggingProperties, CreditCard card, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(CreateCreditCardAsync), watch.ElapsedMilliseconds);
                await Collection.InsertOneAsync(card, cancellationToken: cancellationToken);
                return card;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(CreateCreditCardAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(CreateCreditCardAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<CreditCard?> GetCreditCardByIdAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetCreditCardByIdAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Finance.BuildCreditCardByIdFilter(id, userId);
                return await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetCreditCardByIdAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetCreditCardByIdAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<List<CreditCard>> GetCreditCardsByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetCreditCardsByUserIdAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Finance.BuildCreditCardByUserIdFilter(userId);
                return await Collection.Find(filter).SortBy(c => c.CardName).ToListAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetCreditCardsByUserIdAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetCreditCardsByUserIdAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<CreditCard?> UpdateCreditCardAsync(LoggingProperties loggingProperties, CreditCard card, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(UpdateCreditCardAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Finance.BuildCreditCardByIdFilter(card.Id, card.UserId);
                var result = await Collection.ReplaceOneAsync(filter, card, cancellationToken: cancellationToken);
                return result.ModifiedCount > 0 ? card : null;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(UpdateCreditCardAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(UpdateCreditCardAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<bool> DeleteCreditCardAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(DeleteCreditCardAsync), watch.ElapsedMilliseconds);
                var filter = Filter.Finance.BuildCreditCardByIdFilter(id, userId);
                var result = await Collection.DeleteOneAsync(filter, cancellationToken);
                return result.DeletedCount > 0;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(DeleteCreditCardAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(DeleteCreditCardAsync), watch.ElapsedMilliseconds);
            }
        }
    }
}
