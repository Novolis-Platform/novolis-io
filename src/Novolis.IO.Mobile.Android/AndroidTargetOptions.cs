namespace Novolis.IO.Mobile.Android;

/// <summary>Rules used when resolving an adb device target.</summary>
public sealed class AndroidTargetOptions
{
    /// <summary>Explicit serial. When null, ANDROID_SERIAL is considered.</summary>
    public string? Serial { get; init; }

    /// <summary>Whether multiple ready devices require an explicit serial.</summary>
    public bool RequireExplicitWhenMultiple { get; init; } = true;

    /// <summary>Whether a non-ready matching serial should be returned as a failure.</summary>
    public bool RequireReady { get; init; } = true;
}
