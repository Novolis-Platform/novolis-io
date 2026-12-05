namespace Novolis.IO.Mobile.Android;

/// <summary>Options for validating and installing an APK.</summary>
public sealed class ApkInstallOptions
{
    /// <summary>Target device serial; null uses <c>ANDROID_SERIAL</c> or the first online device.</summary>
    public string? Serial { get; init; }

    /// <summary>Pass <c>-r</c> (replace existing). Default true.</summary>
    public bool Reinstall { get; init; } = true;

    /// <summary>Pass <c>-g</c> (grant all runtime permissions).</summary>
    public bool GrantPermissions { get; init; }

    /// <summary>Pass <c>-d</c> (allow version code downgrade).</summary>
    public bool AllowDowngrade { get; init; }

    /// <summary>When set, post-install verification requires this package id.</summary>
    public string? ExpectedPackageName { get; init; }

    /// <summary>
    /// Optional normalized SHA-256 signing certificate digest expected after install.
    /// Hex and colon-separated hex are accepted.
    /// </summary>
    public string? ExpectedSigningCertificateSha256 { get; init; }

    /// <summary>After install, confirm the package is present when <see cref="ExpectedPackageName"/> is set.</summary>
    public bool VerifyInstalled { get; init; } = true;

    /// <summary>Launch the package after a successful install (needs <see cref="ExpectedPackageName"/>).</summary>
    public bool LaunchAfterInstall { get; init; }

    /// <summary>How long to wait for a ready device before install.</summary>
    public TimeSpan DeviceWaitTimeout { get; init; } = TimeSpan.FromSeconds(45);

    /// <summary>Minimum APK size in bytes (guards empty/truncated files). Default 1 KiB.</summary>
    public long MinApkBytes { get; init; } = 1024;

    /// <summary>Optional maximum APK size in bytes.</summary>
    public long? MaxApkBytes { get; init; }

    /// <summary>Require <c>AndroidManifest.xml</c> and <c>classes.dex</c> zip entries. Default true.</summary>
    public bool RequireApkEntries { get; init; } = true;
}
