namespace Novolis.IO.Mobile.Android;

/// <summary>Pure result of resolving a target from a device list.</summary>
public sealed record AndroidTargetResolution(
    bool Ok,
    AdbDevice? Device,
    AndroidFailure? Failure)
{
    /// <summary>Creates a successful resolution.</summary>
    public static AndroidTargetResolution Success(AdbDevice device) =>
        new(true, device, null);

    /// <summary>Creates a failed resolution.</summary>
    public static AndroidTargetResolution Fail(AndroidFailure failure) =>
        new(false, null, failure);
}
