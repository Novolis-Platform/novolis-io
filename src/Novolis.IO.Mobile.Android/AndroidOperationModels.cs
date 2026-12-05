namespace Novolis.IO.Mobile.Android;

/// <summary>Stable categories for failures reported by Android host operations.</summary>
public enum AndroidFailureKind
{
    /// <summary>The failure does not match a more specific category.</summary>
    Unknown = 0,

    /// <summary>The adb executable could not be located.</summary>
    MissingAdb,

    /// <summary>The local adb server could not be started or reached.</summary>
    ServerUnavailable,

    /// <summary>No adb devices are connected.</summary>
    NoDevices,

    /// <summary>The requested serial is not present.</summary>
    DeviceNotFound,

    /// <summary>More than one ready device exists and no serial was supplied.</summary>
    AmbiguousDevice,

    /// <summary>The handset has not authorized this computer.</summary>
    Unauthorized,

    /// <summary>The transport is present but offline.</summary>
    Offline,

    /// <summary>The host does not have permission to use the transport.</summary>
    NoPermissions,

    /// <summary>The device transport was lost during an operation.</summary>
    Transport,

    /// <summary>The remote command returned a non-zero status.</summary>
    CommandFailed,

    /// <summary>The operation exceeded its configured time limit.</summary>
    Timeout,

    /// <summary>The caller cancelled the operation.</summary>
    Cancelled,

    /// <summary>The local artifact or input was invalid.</summary>
    InvalidInput,

    /// <summary>The package or artifact identity did not match the request.</summary>
    VerificationFailed,

    /// <summary>The selected Android version does not support the operation.</summary>
    NotSupported,

    /// <summary>The device refused the requested action.</summary>
    PermissionDenied,
}
