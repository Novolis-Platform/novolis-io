using System.Diagnostics;
using System.Text;

namespace Novolis.IO.Mobile.Android;

/// <summary>Result of a shell or legacy CLI invocation.</summary>
/// <param name="ExitCode">Process / logical exit code.</param>
/// <param name="StdOut">Captured standard output.</param>
/// <param name="StdErr">Captured standard error.</param>
public sealed record AdbProcessResult(int ExitCode, string StdOut, string StdErr)
{
    /// <summary>Whether <see cref="ExitCode"/> is zero.</summary>
    public bool Ok => ExitCode == 0 && !TimedOut && !Cancelled;

    /// <summary>Whether the process exceeded its timeout.</summary>
    public bool TimedOut { get; init; }

    /// <summary>Whether the caller cancelled the process.</summary>
    public bool Cancelled { get; init; }

    /// <summary>Whether captured output was truncated.</summary>
    public bool Truncated { get; init; }

    /// <summary>Combined diagnostic text (stderr preferred when non-empty).</summary>
    public string Diagnostic =>
        string.IsNullOrWhiteSpace(StdErr) ? StdOut.Trim() : StdErr.Trim();
}
