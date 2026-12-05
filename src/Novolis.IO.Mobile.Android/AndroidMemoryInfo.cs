namespace Novolis.IO.Mobile.Android;

/// <summary>Memory snapshot from <c>/proc/meminfo</c> (kibibytes).</summary>
public sealed class AndroidMemoryInfo
{
    /// <summary>MemTotal kB.</summary>
    public long? MemTotalKb { get; init; }

    /// <summary>MemAvailable kB.</summary>
    public long? MemAvailableKb { get; init; }

    /// <summary>MemFree kB.</summary>
    public long? MemFreeKb { get; init; }

    /// <summary>SwapTotal kB.</summary>
    public long? SwapTotalKb { get; init; }

    /// <summary>SwapFree kB.</summary>
    public long? SwapFreeKb { get; init; }
}
