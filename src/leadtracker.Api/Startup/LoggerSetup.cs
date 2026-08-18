using leadtracker.Domain.Common;
using Serilog;

namespace leadtracker.Api.Startup
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    internal static class LoggerSetup
    {
        internal static WebApplicationBuilder ConfigureSerilog(this WebApplicationBuilder builder)
        {
            var configuration = builder.Configuration;

            Log.Logger = new LoggerConfiguration()
                .ReadFrom.Configuration(configuration)
                .WriteTo.MongoDBBson(
                    databaseUrl: $"{configuration[Constants.MongoDb.ConnectionUri]}{configuration[Constants.MongoDb.DatabaseName]}"
                ).CreateLogger();

            return builder;
        }
    }
}
