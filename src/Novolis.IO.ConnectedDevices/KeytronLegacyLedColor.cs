namespace Novolis.IO.ConnectedDevices;

/// <summary>
/// One RGB color for the factory-firmware FeiMa F_K16 per-key LED map.
/// The vendor tool paints and writes these three bytes as RGB. Lighting-effect
/// colors use HSV words instead; see <see cref="KeytronLegacyLedEffect"/>.
/// </summary>
/// <param name="Red">Red channel.</param>
/// <param name="Green">Green channel.</param>
/// <param name="Blue">Blue channel.</param>
public readonly record struct KeytronLegacyLedColor(byte Red, byte Green, byte Blue)
{
    /// <summary>
    /// The live pad's current per-key color: green.
    /// </summary>
    public static KeytronLegacyLedColor DefaultGreen => new(0x00, 0xFF, 0x00);

    /// <summary>
    /// Returns the three-byte factory representation.
    /// </summary>
    public byte[] ToByteArray() => [Red, Green, Blue];

    /// <summary>
    /// Creates a color from its three-byte representation.
    /// </summary>
    public static KeytronLegacyLedColor FromBytes(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 3)
        {
            throw new ArgumentException(
                "A factory LED map entry requires three bytes.",
                nameof(bytes));
        }

        return new(bytes[0], bytes[1], bytes[2]);
    }

    /// <inheritdoc />
    public override string ToString() => $"RGB {Red}, {Green}, {Blue}";
}
