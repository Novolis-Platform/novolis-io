namespace Novolis.IO.Mobile.Android;

/// <summary>Display size / density from <c>wm</c>.</summary>
public sealed class AndroidDisplayInfo
{
    /// <summary>Physical size line (e.g. 1080x2640).</summary>
    public string? PhysicalSize { get; init; }

    /// <summary>Width pixels when parsed.</summary>
    public int? WidthPx { get; init; }

    /// <summary>Height pixels when parsed.</summary>
    public int? HeightPx { get; init; }

    /// <summary>Density dpi.</summary>
    public int? DensityDpi { get; init; }

    /// <summary>Override density line if present.</summary>
    public string? OverrideDensity { get; init; }
}
