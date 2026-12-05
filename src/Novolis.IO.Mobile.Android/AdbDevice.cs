namespace Novolis.IO.Mobile.Android;

/// <summary>One row from <c>adb devices -l</c>.</summary>
/// <param name="Serial">Transport id / serial.</param>
/// <param name="State">Parsed connection state.</param>
/// <param name="Product">Optional <c>product:</c> tag.</param>
/// <param name="Model">Optional <c>model:</c> tag.</param>
/// <param name="Device">Optional <c>device:</c> tag.</param>
/// <param name="TransportId">Optional <c>transport_id:</c> tag.</param>
public sealed record AdbDevice(
    string Serial,
    AdbDeviceState State,
    string? Product = null,
    string? Model = null,
    string? Device = null,
    string? TransportId = null);
