using Microsoft.Extensions.Logging;

namespace MarketplaceAnalytics
{
    internal sealed class CustomFileLoggerProvider : ILoggerProvider
    {
        private readonly StreamWriter _logFileWriter;
        // Command groups run in parallel and StreamWriter is not thread-safe.
        private readonly Lock _writeLock = new();
        private bool _disposed;

        public CustomFileLoggerProvider() : this(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs"), DateTime.Now, Environment.ProcessId)
        {
        }

        // The process id keeps runs started in the same second apart: a second writer could not open the same file.
        internal CustomFileLoggerProvider(string logsPath, DateTime startedAt, int processId)
        {
            Directory.CreateDirectory(logsPath);
            string logPath = Path.Combine(logsPath, $"log_{startedAt:yyyy_MM_dd_HH_mm_ss}_{processId}.txt");
            _logFileWriter = new StreamWriter(logPath, append: true);
        }

        public ILogger CreateLogger(string categoryName)
        {
            return new CustomFileLogger(categoryName, this);
        }

        internal void Write(string entry)
        {
            lock (_writeLock)
            {
                if (_disposed)
                {
                    return;
                }

                _logFileWriter.WriteLine(entry);
                _logFileWriter.Flush();
            }
        }

        public void Dispose()
        {
            lock (_writeLock)
            {
                _disposed = true;
                _logFileWriter.Dispose();
            }
        }
    }

    internal sealed class CustomFileLogger : ILogger
    {
        private readonly string _categoryName;
        private readonly CustomFileLoggerProvider _provider;

        public CustomFileLogger(string categoryName, CustomFileLoggerProvider provider)
        {
            _categoryName = categoryName;
            _provider = provider;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return logLevel >= LogLevel.Information;
        }

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            // The formatter renders the message template only; the exception has to be written separately.
            string entry = $"[{logLevel}] [{_categoryName}] {formatter(state, exception)}";
            if (exception is not null)
            {
                entry += Environment.NewLine + exception;
            }

            _provider.Write(entry);
        }
    }
}
