using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Museum.Infrastructure;

internal sealed class FileLoggerProvider(string path) : ILoggerProvider
{
    private readonly object _writeLock = new();

    public string Path { get; } = path;

    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    public void Dispose() { }

    private void Write(string entry)
    {
        lock (_writeLock)
        {
            try
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
                File.AppendAllText(Path, entry + Environment.NewLine);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Trace.TraceError($"Не вдалося записати журнал «{Path}»: {ex.Message}{Environment.NewLine}{entry}");
            }
        }
    }

    private sealed class FileLogger(FileLoggerProvider provider, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel level) => level is >= LogLevel.Information and < LogLevel.None;

        public void Log<TState>(LogLevel level, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(level))
                return;

            string entry = $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}] [{level}] [{category}] {formatter(state, exception)}";
            if (exception is not null)
                entry += Environment.NewLine + exception;

            provider.Write(entry);
        }
    }
}
