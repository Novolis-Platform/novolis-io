using System.Diagnostics;
using System.Text;

namespace Novolis.IO.Mobile.Android;

/// <summary>
/// Escape-hatch runner that shells <c>adb</c> as a process.
/// Prefer <see cref="AndroidDebugBridge"/> protocol APIs; this exists for rare CLI-only verbs.
/// </summary>
public interface IAdbProcessRunner
{
    /// <summary>Path to the <c>adb</c> executable in use.</summary>
    string AdbPath { get; }

    /// <summary>Executes <c>adb</c> with <paramref name="args"/>.</summary>
    AdbProcessResult Run(params string[] args);

    /// <summary>
    /// Executes <c>adb</c> asynchronously with a cancellation and timeout boundary.
    /// Existing implementations receive a safe compatibility implementation.
    /// </summary>
    Task<AdbProcessResult> RunAsync(
        TimeSpan timeout,
        CancellationToken cancellationToken = default,
        params string[] args) =>
        Task.Run(() => Run(args), cancellationToken).WaitAsync(timeout, cancellationToken);

    /// <summary>
    /// Executes <c>adb</c> while preserving binary standard output.
    /// Existing implementations receive a UTF-8 compatibility implementation.
    /// </summary>
    async Task<AdbBinaryProcessResult> RunBinaryAsync(
        TimeSpan timeout,
        CancellationToken cancellationToken = default,
        params string[] args)
    {
        var result = await RunAsync(timeout, cancellationToken, args).ConfigureAwait(false);
        return new AdbBinaryProcessResult(
            result.ExitCode,
            Encoding.UTF8.GetBytes(result.StdOut),
            result.StdErr)
        {
            TimedOut = result.TimedOut,
            Cancelled = result.Cancelled,
        };
    }
}
