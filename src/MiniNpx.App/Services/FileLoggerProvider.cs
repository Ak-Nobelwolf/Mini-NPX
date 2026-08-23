using System.Collections;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace MiniNpx.App.Services;

/// <summary>
/// Minimal structured file logger: one JSON object per line under logs/.
/// Message-template parameters are captured into a flat "props" object so
/// entries stay machine-searchable (RunId, Step, Status, DurationMs, ...).
/// ponytail: hand-rolled instead of Serilog - spec asks for structured
/// properties, not sinks; swap for Serilog if richer querying is ever needed.
/// </summary>
public sealed class FileLoggerProvider : ILoggerProvider
{
    private readonly StreamWriter _writer;
    private readonly object _gate = new();

    public FileLoggerProvider(string logDirectory)
    {
        Directory.CreateDirectory(logDirectory);
        var path = Path.Combine(logDirectory, $"mininpx-{DateTime.UtcNow:yyyyMMdd}.log.jsonl");
        _writer = new StreamWriter(
            File.Open(path, FileMode.Append, FileAccess.Write, FileShare.Read),
            new UTF8Encoding(false))
        {
            AutoFlush = true
        };
    }

    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    internal void Write(string line)
    {
        lock (_gate)
        {
            _writer.WriteLine(line);
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _writer.Dispose();
        }
    }

    private sealed class FileLogger(FileLoggerProvider owner, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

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

            var entry = new Dictionary<string, object?>
            {
                ["ts"] = DateTime.UtcNow.ToString("O"),
                ["level"] = logLevel.ToString(),
                ["category"] = category,
                ["message"] = formatter(state, exception)
            };

            if (state is IEnumerable<KeyValuePair<string, object?>> pairs)
            {
                foreach (var p in pairs)
                {
                    if (p.Key != "{OriginalFormat}")
                    {
                        entry[p.Key] = p.Value;
                    }
                }
            }

            if (exception is not null)
            {
                entry["exceptionType"] = exception.GetType().FullName;
                entry["exception"] = exception.ToString();
            }

            owner.Write(JsonSerializer.Serialize(entry));
        }
    }
}
