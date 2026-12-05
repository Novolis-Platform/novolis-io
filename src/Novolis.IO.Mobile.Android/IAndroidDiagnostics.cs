using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Novolis.IO.Mobile.Android;

/// <summary>Common device evidence operations for tools and UI hosts.</summary>
public interface IAndroidDiagnostics
{
    /// <summary>Captures finite, optionally filtered logcat output.</summary>
    Task<AndroidLogcatCapture> CaptureLogcatAsync(
        AndroidLogcatOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>Follows logcat until cancellation.</summary>
    IAsyncEnumerable<string> FollowLogcatAsync(
        AndroidLogcatOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>Captures a PNG screenshot.</summary>
    Task<AndroidScreenshotCapture> CaptureScreenshotAsync(
        string outputPath,
        string? serial = null,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default);

    /// <summary>Captures and optionally writes UIAutomator XML.</summary>
    Task<AndroidUiDumpCapture> DumpUiAsync(
        string? outputPath = null,
        string? serial = null,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default);

    /// <summary>Collects redacted device evidence into one directory.</summary>
    Task<AndroidDiagnosticBundleResult> CollectBundleAsync(
        string outputDirectory,
        string? packageName = null,
        string? serial = null,
        CancellationToken cancellationToken = default);
}
