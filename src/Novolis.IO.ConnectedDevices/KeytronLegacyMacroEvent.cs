namespace Novolis.IO.ConnectedDevices;

/// <summary>
/// One press or release event inside a factory macro.
/// </summary>
/// <param name="UsagePage">0 for press, 1 for release, matching the vendor macro JSON.</param>
/// <param name="Usage">Keyboard usage.</param>
/// <param name="DelayMilliseconds">Delay after the event.</param>
public readonly record struct KeytronLegacyMacroEvent(
    byte UsagePage,
    byte Usage,
    ushort DelayMilliseconds)
{
    /// <summary>
    /// True when this event releases a key.
    /// </summary>
    public bool IsRelease => UsagePage != 0;

    /// <summary>
    /// Returns the four-byte factory representation.
    /// </summary>
    public byte[] ToByteArray() =>
    [
        UsagePage,
        Usage,
        (byte)DelayMilliseconds,
        (byte)(DelayMilliseconds >> 8),
    ];

    /// <summary>
    /// Creates an event from its four-byte representation.
    /// </summary>
    public static KeytronLegacyMacroEvent FromBytes(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 4)
        {
            throw new ArgumentException(
                "A factory macro event requires four bytes.",
                nameof(bytes));
        }

        return new(
            bytes[0],
            bytes[1],
            (ushort)(bytes[2] | bytes[3] << 8));
    }
}
