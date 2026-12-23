using System.Collections.Generic;
using System.Linq;
using Serilog.Core;
using Serilog.Events;

namespace PolyBucket.Api.Diagnostics;

public sealed class TestLogEventCapture : ILogEventSink
{
    private readonly List<string> _messages = new();
    private readonly object _gate = new();

    public static TestLogEventCapture? Current { get; set; }

    public IReadOnlyList<string> Messages
    {
        get
        {
            lock (_gate)
            {
                return _messages.ToList();
            }
        }
    }

    public void Emit(LogEvent logEvent)
    {
        lock (_gate)
        {
            _messages.Add(logEvent.RenderMessage());
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _messages.Clear();
        }
    }

    public string CombinedText() => string.Join('\n', Messages);
}