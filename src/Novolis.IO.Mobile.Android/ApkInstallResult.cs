namespace Novolis.IO.Mobile.Android;

/// <summary>Outcome of <see cref="AndroidAppInstaller.Install"/>.</summary>
public sealed class ApkInstallResult
{
    /// <summary>Creates an install result.</summary>
    public ApkInstallResult(
        bool ok,
        string message,
        string apkPath,
        string? serial = null,
        AndroidPackageInfo? package = null,
        ApkValidationResult? validation = null,
        AdbOperationResult? install = null,
        AndroidFailureKind failureKind = AndroidFailureKind.Unknown)
    {
        Ok = ok;
        Message = message;
        ApkPath = apkPath;
        Serial = serial;
        Package = package;
        Validation = validation;
        Install = install;
        FailureKind = failureKind;
    }

    /// <summary>Whether the workflow succeeded.</summary>
    public bool Ok { get; }

    /// <summary>Human-readable summary.</summary>
    public string Message { get; }

    /// <summary>APK path used.</summary>
    public string ApkPath { get; }

    /// <summary>Device serial used.</summary>
    public string? Serial { get; }

    /// <summary>Package info after verify (when requested).</summary>
    public AndroidPackageInfo? Package { get; }

    /// <summary>Local validation result.</summary>
    public ApkValidationResult? Validation { get; }

    /// <summary>Underlying protocol install result.</summary>
    public AdbOperationResult? Install { get; }

    /// <summary>Stable failure category when the workflow fails.</summary>
    public AndroidFailureKind FailureKind { get; }
}
