namespace LeadTracker.Logging
{
    using Serilog;
    public interface ILoggerProvider
    {
        ILogger GetLogger<T>();
    }
}
