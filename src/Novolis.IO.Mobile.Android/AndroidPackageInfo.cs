namespace Novolis.IO.Mobile.Android;

/// <summary>Installed package snapshot from the device.</summary>
public sealed class AndroidPackageInfo
{
    /// <summary>Package id (e.g. <c>com.novolis.booksmobile</c>).</summary>
    public required string PackageName { get; init; }

    /// <summary><c>pm path</c> APK location when installed.</summary>
    public string? ApkPath { get; init; }

    /// <summary><c>versionName</c> when available.</summary>
    public string? VersionName { get; init; }

    /// <summary><c>versionCode</c> when available.</summary>
    public int? VersionCode { get; init; }

    /// <summary>Signing certificate SHA-256 digest when package-manager output exposes it.</summary>
    public string? SigningCertificateSha256 { get; init; }

    /// <summary>Whether package-manager output confirms the package exists.</summary>
    public bool IsInstalled =>
        !string.IsNullOrWhiteSpace(ApkPath)
        || !string.IsNullOrWhiteSpace(VersionName)
        || VersionCode is not null;
}
