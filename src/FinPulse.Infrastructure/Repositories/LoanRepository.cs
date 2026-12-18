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

    public class LoanRepository : BaseRepository<Loan>, ILoanRepository
    {
        public override string DbCollectionName => Constants.Collection.Loans;
        private readonly IMongoCollection<LoanTransaction> _txCollection;
        private readonly ILogger _logger;

        public LoanRepository(ILoggerProvider logger, IConfiguration configuration, IMongoClient client)
            : base(configuration, client)
        {
            _logger = logger.GetLogger<LoanRepository>();
            var db = client.GetDatabase(configuration[Constants.MongoDb.DatabaseName]);
            _txCollection = db.GetCollection<LoanTransaction>(Constants.Collection.LoanTransactions);
            DefineIndexes();
        }

        protected override void DefineIndexes()
        {
            try
            {
                var loanKeys = Builders<Loan>.IndexKeys;
                Collection.Indexes.CreateOne(new CreateIndexModel<Loan>(
                    loanKeys.Combine(loanKeys.Ascending(l => l.UserId), loanKeys.Ascending(l => l.Status)),
                    new CreateIndexOptions { Name = "idx_loan_user_status" }));

                var txKeys = Builders<LoanTransaction>.IndexKeys;
                _txCollection.Indexes.CreateOne(new CreateIndexModel<LoanTransaction>(
                    txKeys.Combine(txKeys.Ascending(t => t.UserId), txKeys.Ascending(t => t.LoanId), txKeys.Descending(t => t.TransactionDate)),
                    new CreateIndexOptions { Name = "idx_loantx_user_loan_date" }));
            }
            catch { }
        }

        public async Task<Loan> CreateLoanAsync(LoggingProperties loggingProperties, Loan loan, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(CreateLoanAsync), watch.ElapsedMilliseconds);
                await Collection.InsertOneAsync(loan, cancellationToken: cancellationToken);
                return loan;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(CreateLoanAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<Loan?> GetLoanByIdAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Builders<Loan>.Filter.And(
                Builders<Loan>.Filter.Eq(l => l.Id, id),
                Builders<Loan>.Filter.Eq(l => l.UserId, userId));
            return await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<List<Loan>> GetLoansByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Builders<Loan>.Filter.Eq(l => l.UserId, userId);
            return await Collection.Find(filter).SortByDescending(l => l.CreatedOn).ToListAsync(cancellationToken);
        }

        public async Task<Loan?> UpdateLoanAsync(LoggingProperties loggingProperties, Loan loan, CancellationToken cancellationToken = default)
        {
            var filter = Builders<Loan>.Filter.And(
                Builders<Loan>.Filter.Eq(l => l.Id, loan.Id),
                Builders<Loan>.Filter.Eq(l => l.UserId, loan.UserId));
            var result = await Collection.ReplaceOneAsync(filter, loan, cancellationToken: cancellationToken);
            return result.ModifiedCount > 0 ? loan : null;
        }

        public async Task<bool> DeleteLoanAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Builders<Loan>.Filter.And(
                Builders<Loan>.Filter.Eq(l => l.Id, id),
                Builders<Loan>.Filter.Eq(l => l.UserId, userId));
            var result = await Collection.DeleteOneAsync(filter, cancellationToken);
            if (result.DeletedCount > 0)
            {
                var txFilter = Builders<LoanTransaction>.Filter.And(
                    Builders<LoanTransaction>.Filter.Eq(t => t.LoanId, id),
                    Builders<LoanTransaction>.Filter.Eq(t => t.UserId, userId));
                await _txCollection.DeleteManyAsync(txFilter, cancellationToken);
                return true;
            }
            return false;
        }

        public async Task<LoanTransaction> CreateLoanTransactionAsync(LoggingProperties loggingProperties, LoanTransaction tx, CancellationToken cancellationToken = default)
        {
            await _txCollection.InsertOneAsync(tx, cancellationToken: cancellationToken);
            return tx;
        }

        public async Task<List<LoanTransaction>> GetLoanTransactionsAsync(LoggingProperties loggingProperties, string loanId, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Builders<LoanTransaction>.Filter.And(
                Builders<LoanTransaction>.Filter.Eq(t => t.LoanId, loanId),
                Builders<LoanTransaction>.Filter.Eq(t => t.UserId, userId));
            return await _txCollection.Find(filter).SortByDescending(t => t.TransactionDate).ToListAsync(cancellationToken);
        }

        public async Task<List<LoanTransaction>> GetAllLoanTransactionsByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
        {
            var filter = Builders<LoanTransaction>.Filter.Eq(t => t.UserId, userId);
            return await _txCollection.Find(filter).SortByDescending(t => t.TransactionDate).ToListAsync(cancellationToken);
        }
    }
}
