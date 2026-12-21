namespace Novolis.IO.ConnectedDevices;

/// <summary>
/// One 10-byte lighting-effect record returned by command 0x03.
/// </summary>
/// <param name="Layer">The layer or 0xFF current-effect selector.</param>
/// <param name="Mode">The effect mode.</param>
/// <param name="Brightness">Master brightness.</param>
/// <param name="Speed">Animation speed.</param>
/// <param name="Flags">Firmware flag byte.</param>
/// <param name="Hue">HSV hue as a big-endian wire word, scaled to ColorModeParam1.</param>
/// <param name="Saturation">HSV saturation as a big-endian wire word, scaled to ColorModeParam2.</param>
/// <param name="Value">HSV value as a big-endian wire word, scaled to ColorModeParam3.</param>
public readonly record struct KeytronLegacyLedEffect(
    byte Layer,
    byte Mode,
    byte Brightness,
    byte Speed,
    byte Flags,
    ushort Hue,
    ushort Saturation,
    ushort Value)
{
    /// <summary>
    /// Vendor flag that selects the built-in rainbow palette.
    /// keyboardtool sets this when the rainbow color button is chosen.
    /// </summary>
    public const byte RainbowPaletteFlag = 0x01;

    /// <summary>
    /// Vendor flag that applies the HSV color words to the LEDs.
    /// keyboardtool FUN_140015d00 sets bit 1 when a custom color is chosen.
    /// </summary>
    public const byte CustomColorFlag = 0x02;

    /// <summary>
    /// Highest brightness accepted by the F_K16 vendor profile.
    /// </summary>
    public const byte MaxBrightness = 5;

    /// <summary>
    /// Highest animation speed accepted by the F_K16 vendor profile.
    /// </summary>
    public const byte MaxSpeed = 5;

    /// <summary>
    /// A conservative custom green effect.
    /// </summary>
    public static KeytronLegacyLedEffect Default =>
        new(0, (byte)KeytronLegacyLedEffectMode.Custom, 0x04, 0x02, CustomColorFlag, 85, 255, 255);

    /// <summary>
    /// The effect color converted from the stored HSV words for UI preview.
    /// </summary>
    public KeytronLegacyLedColor Color
    {
        get
        {
            var (red, green, blue) = new KeytronLegacyLightingSettings(
                Mode,
                Brightness,
                Speed,
                true,
                ToByte(Hue),
                ToByte(Saturation),
                ToByte(Value)).ToRgb();
            return new(red, green, blue);
        }
    }

    /// <summary>
    /// Returns the 10-byte factory record. Color channels are HSV words, high
    /// byte first, matching keyboardtool FUN_140019120.
    /// </summary>
    public byte[] ToRecordBytes() =>
    [
        Mode,
        Brightness,
        Speed,
        Flags,
        (byte)(Hue >> 8),
        (byte)Hue,
        (byte)(Saturation >> 8),
        (byte)Saturation,
        (byte)(Value >> 8),
        (byte)Value,
    ];

    /// <summary>
    /// Parses a command-0x03 payload that does not include the HID report id.
    /// </summary>
    public static bool TryParse(ReadOnlySpan<byte> payload, out KeytronLegacyLedEffect effect)
    {
        effect = default;
        if (payload.Length < 13 || payload[0] != 0x03)
        {
            return false;
        }

        var layer = payload[1];
        if (layer == 0xFF)
        {
            effect = new(
                layer,
                payload[3],
                0,
                0,
                payload[2],
                0,
                0,
                0);
            return true;
        }

        if (payload[2] != 0x0A)
        {
            return false;
        }

        effect = new(
            layer,
            payload[3],
            payload[4],
            payload[5],
            payload[6],
            ReadWord(payload[7], payload[8]),
            ReadWord(payload[9], payload[10]),
            ReadWord(payload[11], payload[12]));
        return true;
    }

    /// <summary>
    /// Converts this effect into the lighting-settings shape used by the lab.
    /// </summary>
    public KeytronLegacyLightingSettings ToLightingSettings() =>
        new(
            Mode,
            Brightness,
            Speed,
            (Flags & CustomColorFlag) != 0 || Mode == (byte)KeytronLegacyLedEffectMode.Custom,
            ToByte(Hue),
            ToByte(Saturation),
            ToByte(Value));

    private static ushort ReadWord(byte high, byte low) =>
        (ushort)((high << 8) | low);

    private static byte ToByte(ushort value) =>
        (byte)Math.Min(value, (ushort)255);
}
