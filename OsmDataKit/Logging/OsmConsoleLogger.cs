namespace OsmDataKit.Logging;

using Microsoft.Extensions.Logging;
using OsmDataKit.Internal;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

public sealed class OsmConsoleLogger : ILogger
{
    // The console is shared by all instances
    private static readonly object _consoleLock = new();

    private readonly LogLevel _minLevel;
    private readonly bool _coloringEnabled = Environment.GetEnvironmentVariable("NO_COLOR") == null;
    private readonly AsyncLocal<int> _depth = new();

    static OsmConsoleLogger()
    {
        try
        {
            Console.OutputEncoding = Encoding.UTF8;
        }
        catch (IOException)
        {
            // The process has no console
        }
    }

    public OsmConsoleLogger(LogLevel minLevel = LogLevel.Information)
    {
        _minLevel = minLevel;
    }

    public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None && logLevel >= _minLevel;

    public IDisposable BeginScope<TState>(TState state) where TState : notnull
    {
        _depth.Value++;
        return new Scope(this);
    }

    public void Log<TState>(
        LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        Guard.NotNull(formatter);

        if (!IsEnabled(logLevel))
            return;

        var message = formatter(state, exception);

        if (exception != null)
            message += Environment.NewLine + exception;

        Write(message, LevelColor(logLevel));
    }

    public void Info(string message) => Write(LogLevel.Information, message);

    public void Info(string message, Action action) => Handle(message, action, endColor: null);

    public T Info<T>(string message, Func<T> action) => Handle(message, action, endColor: null);

    public void Success(string message, Action action) => Handle(message, action, endColor: ConsoleColor.Green);

    public T Success<T>(string message, Func<T> action) => Handle(message, action, endColor: ConsoleColor.Green);

    public void Warning(string message) => Write(LogLevel.Warning, message);

    private void Handle(string message, Action action, ConsoleColor? endColor)
    {
        Guard.NotNull(action);

        Handle(
            message,
            () =>
            {
                action();
                return true;
            },
            endColor);
    }

    private T Handle<T>(string message, Func<T> action, ConsoleColor? endColor)
    {
        Guard.NotNull(action);

        Write(LogLevel.Information, $"{message} - started...");
        var stopwatch = Stopwatch.StartNew();
        T result;
        _depth.Value++;

        try
        {
            result = action();
        }
        catch (OperationCanceledException)
        {
            _depth.Value--;
            Write(LogLevel.Warning, $"{message} - canceled in {TimedLogger.FormattedLatency(stopwatch.Elapsed)}");
            throw;
        }
        catch
        {
            _depth.Value--;
            Write(LogLevel.Error, $"{message} - failed in {TimedLogger.FormattedLatency(stopwatch.Elapsed)}");
            throw;
        }

        _depth.Value--;

        if (IsEnabled(LogLevel.Information))
            Write($"{message} - completed in {TimedLogger.FormattedLatency(stopwatch.Elapsed)}", endColor);

        return result;
    }

    private void Write(LogLevel logLevel, string message)
    {
        if (IsEnabled(logLevel))
            Write(message, LevelColor(logLevel));
    }

    private void Write(string message, ConsoleColor? color)
    {
        var indent = string.Concat(Enumerable.Repeat("- ", _depth.Value));
        var line = $"{DateTimeOffset.Now:HH:mm:ss} {indent}{message}";

        lock (_consoleLock)
        {
            if (!_coloringEnabled || color == null)
            {
                Console.WriteLine(line);
                return;
            }

            var origColor = Console.ForegroundColor;
            Console.ForegroundColor = color.Value;
            Console.WriteLine(line);
            Console.ForegroundColor = origColor;
        }
    }

    private static ConsoleColor? LevelColor(LogLevel logLevel) =>
        logLevel switch
        {
            LogLevel.Trace or LogLevel.Debug => ConsoleColor.DarkGray,
            LogLevel.Warning => ConsoleColor.Yellow,
            LogLevel.Error or LogLevel.Critical => ConsoleColor.Red,
            _ => null,
        };

    private sealed class Scope : IDisposable
    {
        private readonly OsmConsoleLogger _logger;
        private bool _disposed;

        public Scope(OsmConsoleLogger logger)
        {
            _logger = logger;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _logger._depth.Value--;
        }
    }
}
