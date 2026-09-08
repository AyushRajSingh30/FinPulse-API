namespace taskmanager.Application.Interfaces.Services
{
    using Serilog;

    /// <summary>
    /// Provider interface for resolving Serilog ILogger instances typed to a specific contextual class.
    /// </summary>
    public interface ILoggerProvider
    {
        /// <summary>
        /// Creates or retrieves a contextual logger for class type <typeparamref name="T"/>.
        /// </summary>
        ILogger GetLogger<T>();
    }
}
