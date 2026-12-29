namespace OsmDataKit.Internal;

using Microsoft.Extensions.Logging;
using System;
using System.Diagnostics;

internal static class TimedLogger
{
    public static void Timed(this ILogger logger, LogLevel logLevel, string name, Action action) =>
        logger.Timed(
            logLevel,
            name,
            () =>
            {
                action();
                return true;
            });

    public static T Timed<T>(this ILogger logger, LogLevel logLevel, string name, Func<T> action)
    {
        if (!logger.IsEnabled(logLevel))
            return action();

        logger.Log(logLevel, "{Step} - started...", name);
        var stopwatch = Stopwatch.StartNew();
        var scope = logger.BeginScope(name);
        T result;

        try
        {
            result = action();
        }
        catch (OperationCanceledException)
        {
            scope?.Dispose();
            logger.LogWarning("{Step} - canceled in {Elapsed}", name, FormattedLatency(stopwatch.Elapsed));
            throw;
        }
        catch
        {
            scope?.Dispose();
            logger.LogError("{Step} - failed in {Elapsed}", name, FormattedLatency(stopwatch.Elapsed));
            throw;
        }

        scope?.Dispose();
        logger.Log(logLevel, "{Step} - completed in {Elapsed}", name, FormattedLatency(stopwatch.Elapsed));
        return result;
    }

    public static string FormattedLatency(TimeSpan timeSpan) =>
        timeSpan.Hours > 0
            ? $@"{timeSpan:h\:mm\:ss}"
            : timeSpan.Minutes > 0
                ? $@"{timeSpan:m\:ss}"
                : timeSpan.Seconds > 0
                    ? $@"{timeSpan:s\.fff} s"
                    : timeSpan.Milliseconds + " ms";
}
