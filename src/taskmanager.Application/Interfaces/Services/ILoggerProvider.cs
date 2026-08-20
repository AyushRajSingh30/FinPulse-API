namespace taskmanager.Application.Interfaces.Services
{
    using Serilog;
    public interface ILoggerProvider
    {
        ILogger GetLogger<T>();
    }
}
