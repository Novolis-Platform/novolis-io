namespace Novolis.IO.Mobile.Android;

/// <summary>Common limits for cancellable Android operations.</summary>
public sealed class AndroidOperationOptions
{
    /// <summary>Default maximum time for a finite operation.</summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(45);

    /// <summary>Maximum captured text for one operation.</summary>
    public int MaxOutputCharacters { get; init; } = 512 * 1024;

    /// <summary>Validates this option set.</summary>
    public void Validate()
    {
        if (Timeout <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(Timeout));
        if (MaxOutputCharacters <= 0)
            throw new ArgumentOutOfRangeException(nameof(MaxOutputCharacters));
    }
}
