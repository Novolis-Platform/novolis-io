using System.Text;
using AdvancedSharpAdbClient;
using AdvancedSharpAdbClient.Models;
using AdvancedSharpAdbClient.Receivers;

namespace Novolis.IO.Mobile.Android;

/// <summary>
/// Narrow protocol seam used by <see cref="AndroidDebugBridge"/>.
/// Implementations can be replaced by deterministic fakes in tests.
/// </summary>
public interface IAndroidAdbBackend
{
    /// <summary>Lists devices known by the local adb server.</summary>
    IReadOnlyList<AdbDevice> ListDevices();

    /// <summary>Lists devices asynchronously.</summary>
    Task<IReadOnlyList<AdbDevice>> ListDevicesAsync(CancellationToken cancellationToken = default);

    /// <summary>Runs a command against one resolved serial.</summary>
    AdbProcessResult Shell(string command, string serial);

    /// <summary>Runs a command asynchronously against one resolved serial.</summary>
    Task<AdbProcessResult> ShellAsync(
        string command,
        string serial,
        CancellationToken cancellationToken = default);

    /// <summary>Installs one APK.</summary>
    AdbOperationResult Install(string apkPath, string serial, string[] installArguments);

    /// <summary>Installs one APK asynchronously.</summary>
    Task<AdbOperationResult> InstallAsync(
        string apkPath,
        string serial,
        string[] installArguments,
        CancellationToken cancellationToken = default);

    /// <summary>Uninstalls a package.</summary>
    AdbOperationResult Uninstall(string packageName, string serial);

    /// <summary>Uninstalls a package asynchronously.</summary>
    Task<AdbOperationResult> UninstallAsync(
        string packageName,
        string serial,
        CancellationToken cancellationToken = default);

    /// <summary>Pushes a local file.</summary>
    AdbOperationResult Push(string localPath, string remotePath, string serial);

    /// <summary>Pushes a local file asynchronously.</summary>
    Task<AdbOperationResult> PushAsync(
        string localPath,
        string remotePath,
        string serial,
        CancellationToken cancellationToken = default);

    /// <summary>Pulls a remote file.</summary>
    AdbOperationResult Pull(string remotePath, string localPath, string serial);

    /// <summary>Pulls a remote file asynchronously.</summary>
    Task<AdbOperationResult> PullAsync(
        string remotePath,
        string localPath,
        string serial,
        CancellationToken cancellationToken = default);
}
