namespace Novolis.IO.Mobile.Android;

/// <summary>Outcome of local APK validation (no device required).</summary>
public sealed class ApkValidationResult
{
    /// <summary>Creates a validation result.</summary>
    public ApkValidationResult(
        bool ok,
        string apkPath,
        long sizeBytes,
        IReadOnlyList<string> errors,
        IReadOnlyList<string>? warnings = null,
        AndroidArtifactKind artifactKind = AndroidArtifactKind.Unknown)
    {
        Ok = ok;
        ApkPath = apkPath;
        SizeBytes = sizeBytes;
        Errors = errors;
        Warnings = warnings ?? [];
        ArtifactKind = artifactKind;
    }

    /// <summary>Whether validation passed.</summary>
    public bool Ok { get; }

    /// <summary>Resolved full path.</summary>
    public string ApkPath { get; }

    /// <summary>File size in bytes (0 when missing).</summary>
    public long SizeBytes { get; }

    /// <summary>Blocking problems.</summary>
    public IReadOnlyList<string> Errors { get; }

    /// <summary>Non-blocking notes.</summary>
    public IReadOnlyList<string> Warnings { get; }

    /// <summary>Detected local artifact kind.</summary>
    public AndroidArtifactKind ArtifactKind { get; }

    /// <summary>Success factory.</summary>
    public static ApkValidationResult Success(
        string apkPath,
        long sizeBytes,
        IReadOnlyList<string>? warnings = null,
        AndroidArtifactKind artifactKind = AndroidArtifactKind.Apk) =>
        new(true, apkPath, sizeBytes, [], warnings, artifactKind);

    /// <summary>Failure factory.</summary>
    public static ApkValidationResult Fail(
        string apkPath,
        long sizeBytes,
        params string[] errors) =>
        new(false, apkPath, sizeBytes, errors, artifactKind: AndroidArtifactKind.Unknown);
}
