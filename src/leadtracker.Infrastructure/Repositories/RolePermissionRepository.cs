using leadtracker.Application.DTOs.Common;
using leadtracker.Application.Interfaces.Repositories;
using leadtracker.Application.Logging;
using leadtracker.Domain.Common;
using leadtracker.Domain.Entities;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using Serilog;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace leadtracker.Infrastructure.Repositories
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = leadtracker.Application.Interfaces.Services.ILoggerProvider;

    public class RolePermissionRepository : BaseRepository<RolePermission>, IRolePermissionRepository
    {
        public override string DbCollectionName => Constants.Collection.RolePermissions;
        private readonly ILogger _logger;

        public RolePermissionRepository(ILoggerProvider logger, IConfiguration configuration, IMongoClient client) : base(configuration, client)
        {
            _logger = logger.GetLogger<RolePermissionRepository>();
        }

        public async Task CreateAsync(LoggingProperties loggingProperties, RolePermission rolePermission, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(CreateAsync), watch.ElapsedMilliseconds);

                await Collection.InsertOneAsync(rolePermission, null, cancellationToken);
            }
            finally
            {
                watch.Stop();
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(CreateAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<RolePermission?> GetByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetByUserIdAsync), watch.ElapsedMilliseconds);

                var filter = Builders<RolePermission>.Filter.Eq(rp => rp.UserId, userId);
                return await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
            }
            finally
            {
                watch.Stop();
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(GetByUserIdAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task UpdateAsync(LoggingProperties loggingProperties, RolePermission rolePermission, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(UpdateAsync), watch.ElapsedMilliseconds);

                var filter = Builders<RolePermission>.Filter.Eq(rp => rp.Id, rolePermission.Id);
                await Collection.ReplaceOneAsync(filter, rolePermission, new ReplaceOptions { IsUpsert = true }, cancellationToken);
            }
            finally
            {
                watch.Stop();
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(UpdateAsync), watch.ElapsedMilliseconds);
            }
        }
    }
}
