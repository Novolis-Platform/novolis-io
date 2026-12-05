namespace Novolis.IO.Mobile.Android;

/// <summary>Local Android artifact categories understood by the installer.</summary>
public enum AndroidArtifactKind
{
    /// <summary>One installable APK.</summary>
    Apk,

    /// <summary>A split APK archive such as .apks.</summary>
    SplitSet,

    /// <summary>An XAPK bundle requiring an external bundle installer.</summary>
    Xapk,

    /// <summary>An unrecognized file extension.</summary>
    Unknown,
}
