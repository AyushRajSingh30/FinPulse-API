using leadtracker.Application.Interfaces.Services;
using Serilog;
using System.Diagnostics.CodeAnalysis;

namespace leadtracker.Infrastructure.Logging
{

    /// <summary>
    /// Log.Context<T>() is used to create a logger that is associated with a specific type. This allows you to include the type name in the log output, which can be useful for identifying where log messages are coming from. And Loggermethod return ILogger and we get information and so on
    /// </summary>
    [ExcludeFromCodeCoverage]
    public class LoggerProvider : ILoggerProvider
    {
        public ILogger GetLogger<T>()
        {
            return Log.ForContext<T>();
        }
    }
}
