using System.Diagnostics;
using System.Text;

namespace Novolis.IO.Mobile.Android;

/// <summary>Result of a process whose standard output may contain binary data.</summary>
public sealed record AdbBinaryProcessResult(int ExitCode, byte[] StdOut, string StdErr)
{
    /// <summary>Whether the process completed successfully.</summary>
    public bool Ok => ExitCode == 0 && !TimedOut && !Cancelled;

    /// <summary>Whether the process exceeded its timeout.</summary>
    public bool TimedOut { get; init; }

    /// <summary>Whether the caller cancelled the process.</summary>
    public bool Cancelled { get; init; }

    /// <summary>Combined diagnostic text.</summary>
    public string Diagnostic => string.IsNullOrWhiteSpace(StdErr) ? "" : StdErr.Trim();
}
