namespace Novolis.IO.ConnectedDevices;

/// <summary>
/// One 10-byte lighting-effect record returned by command 0x03.
/// </summary>
/// <param name="Layer">The layer or 0xFF current-effect selector.</param>
/// <param name="Mode">The effect mode.</param>
/// <param name="Brightness">Master brightness.</param>
/// <param name="Speed">Animation speed.</param>
/// <param name="Flags">Firmware flag byte.</param>
/// <param name="Color">Effect color.</param>
/// <param name="Extra0">First trailing firmware byte.</param>
/// <param name="Extra1">Second trailing firmware byte.</param>
/// <param name="Extra2">Third trailing firmware byte.</param>
public readonly record struct KeytronLegacyLedEffect(
    byte Layer,
    byte Mode,
    byte Brightness,
    byte Speed,
    byte Flags,
    KeytronLegacyLedColor Color,
    byte Extra0,
    byte Extra1,
    byte Extra2)
{
    /// <summary>
    /// A conservative custom green effect matching the live pad.
    /// </summary>
    public static KeytronLegacyLedEffect Default =>
        new(0, (byte)KeytronLegacyLedEffectMode.Custom, 0x04, 0x02, 0, KeytronLegacyLedColor.DefaultGreen, 0xFF, 0x00, 0xFF);

    /// <summary>
    /// Returns the 10-byte factory record.
    /// </summary>
    public byte[] ToRecordBytes() =>
    [
        Mode,
        Brightness,
        Speed,
        Flags,
        Color.Red,
        Color.Green,
        Color.Blue,
        Extra0,
        Extra1,
        Extra2,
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
                default,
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
            new KeytronLegacyLedColor(payload[7], payload[8], payload[9]),
            payload[10],
            payload[11],
            payload[12]);
        return true;
    }

    /// <summary>
    /// Converts this effect into the older lighting-settings shape used by the lab.
    /// </summary>
    public KeytronLegacyLightingSettings ToLightingSettings() =>
        KeytronLegacyLightingSettings.FromRgb(
            Color.Red,
            Color.Green,
            Color.Blue,
            Mode,
            Brightness,
            Speed) with
        {
            Custom = Mode == (byte)KeytronLegacyLedEffectMode.Custom,
        };
}
