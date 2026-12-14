using System.Collections.Concurrent;
using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting.Display;

namespace StockSystem.Tests;

public sealed class LogCollector : ILogEventSink
{
    private readonly ConcurrentQueue<string> _lines = new();

    // Same message format as the application's console output.
    private readonly MessageTemplateTextFormatter _formatter = new("[{Level}] {Message:lj}");

    public void Emit(LogEvent logEvent)
    {
        var writer = new StringWriter();
        _formatter.Format(logEvent, writer);
        _lines.Enqueue(writer.ToString());
    }

    public string All => string.Join('\n', _lines);

    /// <summary>The line is written just after the response is sent, so allow it a moment to arrive.</summary>
    public async Task<string> LineContaining(string text)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var line = _lines.LastOrDefault(l => l.Contains(text, StringComparison.Ordinal));
            if (line != null) return line;
            await Task.Delay(20);
        }
        throw new Xunit.Sdk.XunitException($"No log line containing '{text}'. Lines:\n{All}");
    }
}
