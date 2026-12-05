namespace Novolis.IO.Mobile.Android;

/// <summary>Connection state reported by <c>adb devices</c>.</summary>
public enum AdbDeviceState
{
    /// <summary>Unrecognized or empty state token.</summary>
    Unknown = 0,

    /// <summary>Ready for commands.</summary>
    Device,

    /// <summary>USB debugging not authorized on the handset.</summary>
    Unauthorized,

    /// <summary>Device is offline.</summary>
    Offline,

    /// <summary>No permissions (common on Linux without udev rules).</summary>
    NoPermissions,

    /// <summary>Bootloader mode.</summary>
    Bootloader,

    /// <summary>Recovery mode.</summary>
    Recovery,

    /// <summary>Sideload mode.</summary>
    Sideload,
}
