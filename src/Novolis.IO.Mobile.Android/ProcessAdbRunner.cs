using System.Diagnostics;
using System.Text;

namespace Novolis.IO.Mobile.Android;

/// <summary>Default <see cref="IAdbProcessRunner"/> (CLI escape hatch).</summary>
public sealed class ProcessAdbRunner : IAdbProcessRunner
{
    /// <summary>Creates a runner, locating <c>adb</c> automatically when <paramref name="adbPath"/> is null.</summary>
    public ProcessAdbRunner(string? adbPath = null) =>
        AdbPath = AdbLocator.Resolve(adbPath);

    /// <inheritdoc />
    public string AdbPath { get; }

    /// <inheritdoc />
    public AdbProcessResult Run(params string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        if (!File.Exists(AdbPath))
            throw new FileNotFoundException($"adb executable not found: {AdbPath}", AdbPath);

        var psi = new ProcessStartInfo(AdbPath)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var arg in args)
            psi.ArgumentList.Add(arg);

        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException($"Could not start adb at '{AdbPath}'.");
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();
        return new AdbProcessResult(process.ExitCode, stdout, stderr);
    }

    /// <inheritdoc />
    public async Task<AdbProcessResult> RunAsync(
        TimeSpan timeout,
        CancellationToken cancellationToken = default,
        params string[] args)
    {
        if (timeout <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(timeout));
        ArgumentNullException.ThrowIfNull(args);

        using var process = Start(args);
        try
        {
            var stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken).WaitAsync(timeout, cancellationToken).ConfigureAwait(false);
            var stdout = await stdoutTask.ConfigureAwait(false);
            var stderr = await stderrTask.ConfigureAwait(false);
            return new AdbProcessResult(process.ExitCode, stdout, stderr);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            TryKill(process);
            return new AdbProcessResult(1, "", "adb operation cancelled.")
            {
                Cancelled = true,
            };
        }
        catch (TimeoutException)
        {
            TryKill(process);
            return new AdbProcessResult(1, "", $"adb operation timed out after {timeout}.")
            {
                TimedOut = true,
            };
        }
    }

    /// <inheritdoc />
    public async Task<AdbBinaryProcessResult> RunBinaryAsync(
        TimeSpan timeout,
        CancellationToken cancellationToken = default,
        params string[] args)
    {
        if (timeout <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(timeout));
        ArgumentNullException.ThrowIfNull(args);

        using var process = Start(args);
        using var output = new MemoryStream();
        try
        {
            var copyTask = process.StandardOutput.BaseStream.CopyToAsync(output, cancellationToken);
            var stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken).WaitAsync(timeout, cancellationToken).ConfigureAwait(false);
            await copyTask.ConfigureAwait(false);
            var stderr = await stderrTask.ConfigureAwait(false);
            return new AdbBinaryProcessResult(process.ExitCode, output.ToArray(), stderr);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            TryKill(process);
            return new AdbBinaryProcessResult(1, [], "adb operation cancelled.")
            {
                Cancelled = true,
            };
        }
        catch (TimeoutException)
        {
            TryKill(process);
            return new AdbBinaryProcessResult(1, [], $"adb operation timed out after {timeout}.")
            {
                TimedOut = true,
            };
        }
    }

    private Process Start(string[] args)
    {
        if (!File.Exists(AdbPath))
            throw new FileNotFoundException($"adb executable not found: {AdbPath}", AdbPath);

        var psi = new ProcessStartInfo(AdbPath)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var arg in args)
            psi.ArgumentList.Add(arg);

        return Process.Start(psi)
            ?? throw new InvalidOperationException($"Could not start adb at '{AdbPath}'.");
    }

    private static void TryKill(Process process)
    {
        try
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
        }
        catch
        {
            // The process may have exited between HasExited and Kill.
        }
    }
}
