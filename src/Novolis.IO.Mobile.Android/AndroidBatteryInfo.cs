namespace Novolis.IO.Mobile.Android;

/// <summary>Battery fields from <c>dumpsys battery</c>.</summary>
public sealed class AndroidBatteryInfo
{
    /// <summary>Charge percent (0–100 scale).</summary>
    public int? Level { get; init; }

    /// <summary>Scale denominator (usually 100).</summary>
    public int? Scale { get; init; }

    /// <summary>BatteryManager status code (2=charging, 3=discharging, 5=full, …).</summary>
    public int? Status { get; init; }

    /// <summary>BatteryManager health code.</summary>
    public int? Health { get; init; }

    /// <summary>Millivolts.</summary>
    public int? VoltageMv { get; init; }

    /// <summary>Tenths of a degree Celsius (369 → 36.9°C).</summary>
    public int? TemperatureTenthsC { get; init; }

    /// <summary>Chemistry string (e.g. Li-ion).</summary>
    public string? Technology { get; init; }

    /// <summary>AC powered.</summary>
    public bool? AcPowered { get; init; }

    /// <summary>USB powered.</summary>
    public bool? UsbPowered { get; init; }

    /// <summary>Wireless powered.</summary>
    public bool? WirelessPowered { get; init; }

    /// <summary>Present flag.</summary>
    public bool? Present { get; init; }

    /// <summary>Temperature in Celsius when tenths are known.</summary>
    public double? TemperatureCelsius =>
        TemperatureTenthsC is int t ? t / 10.0 : null;

    /// <summary>Human status label.</summary>
    public string StatusLabel => Status switch
    {
        1 => "unknown",
        2 => "charging",
        3 => "discharging",
        4 => "not charging",
        5 => "full",
        _ => Status?.ToString() ?? "—",
    };
}
