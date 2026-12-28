using System.Diagnostics;

namespace CommunityToolkit.Maui.Markup.UnitTests.Base;

sealed class TraceWarningRecorder : TraceListener
{
	readonly List<string> messages = [];

	public TraceWarningRecorder() => Trace.Listeners.Add(this);

	public IReadOnlyList<string> Messages => messages;

	public override void TraceEvent(TraceEventCache? eventCache, string source, TraceEventType eventType, int id, string? message)
	{
		if (eventType is TraceEventType.Warning)
		{
			messages.Add(message ?? string.Empty);
		}
	}

	public override void Write(string? message)
	{
	}

	public override void WriteLine(string? message)
	{
	}

	protected override void Dispose(bool disposing)
	{
		Trace.Listeners.Remove(this);
		base.Dispose(disposing);
	}
}