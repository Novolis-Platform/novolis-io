namespace Novolis.IO.Mobile.Android;

/// <summary>Structured failure data that can be rendered by a UI or CLI.</summary>
public sealed record AndroidFailure(
    AndroidFailureKind Kind,
    string Message,
    string? Serial = null,
    string? Command = null,
    int? ExitCode = null,
    Exception? Exception = null)
{
    /// <summary>Creates a failure from a device state.</summary>
    public static AndroidFailure ForDevice(AdbDevice device) =>
        new(
            device.State switch
            {
                AdbDeviceState.Unauthorized => AndroidFailureKind.Unauthorized,
                AdbDeviceState.Offline => AndroidFailureKind.Offline,
                AdbDeviceState.NoPermissions => AndroidFailureKind.NoPermissions,
                _ => AndroidFailureKind.Transport,
            },
            $"Device '{device.Serial}' is {device.State}; a ready 'device' state is required.",
            device.Serial);
}
