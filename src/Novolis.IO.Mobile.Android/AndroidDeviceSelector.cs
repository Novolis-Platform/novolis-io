namespace Novolis.IO.Mobile.Android;

/// <summary>Deterministic device-target selection shared by the library, CLI, and UI.</summary>
public static class AndroidDeviceSelector
{
    /// <summary>
    /// Resolves a device without silently choosing among multiple ready devices.
    /// </summary>
    public static AndroidTargetResolution Resolve(
        IReadOnlyList<AdbDevice> devices,
        AndroidTargetOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(devices);
        options ??= new AndroidTargetOptions();

        var requested = ResolveSerial(options.Serial);
        if (!string.IsNullOrWhiteSpace(requested))
        {
            var match = devices.FirstOrDefault(
                d => string.Equals(d.Serial, requested, StringComparison.OrdinalIgnoreCase));
            if (match is null)
            {
                return AndroidTargetResolution.Fail(
                    new AndroidFailure(
                        AndroidFailureKind.DeviceNotFound,
                        $"Device '{requested}' was not found.",
                        requested));
            }

            if (options.RequireReady && match.State != AdbDeviceState.Device)
            {
                return AndroidTargetResolution.Fail(AndroidFailure.ForDevice(match));
            }

            return AndroidTargetResolution.Success(match);
        }

        if (devices.Count == 0)
        {
            return AndroidTargetResolution.Fail(
                new AndroidFailure(
                    AndroidFailureKind.NoDevices,
                    "No adb devices are connected."));
        }

        var ready = devices
            .Where(d => d.State == AdbDeviceState.Device)
            .ToArray();
        if (ready.Length == 0)
        {
            var first = devices[0];
            return AndroidTargetResolution.Fail(AndroidFailure.ForDevice(first));
        }

        if (options.RequireExplicitWhenMultiple && ready.Length > 1)
        {
            var serials = string.Join(", ", ready.Select(d => d.Serial));
            return AndroidTargetResolution.Fail(
                new AndroidFailure(
                    AndroidFailureKind.AmbiguousDevice,
                    $"Multiple ready devices are connected ({serials}); specify a serial.",
                    Command: "devices"));
        }

        return AndroidTargetResolution.Success(ready[0]);
    }

    /// <summary>Returns an explicit serial or the configured ANDROID_SERIAL.</summary>
    public static string? ResolveSerial(string? serial) =>
        !string.IsNullOrWhiteSpace(serial)
            ? serial.Trim()
            : Environment.GetEnvironmentVariable("ANDROID_SERIAL") is { } env
                && !string.IsNullOrWhiteSpace(env)
                ? env.Trim()
                : null;
}
