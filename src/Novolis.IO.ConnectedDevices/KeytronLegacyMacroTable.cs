namespace Novolis.IO.ConnectedDevices;

/// <summary>
/// The factory macro index and unit tables.
/// </summary>
public sealed class KeytronLegacyMacroTable
{
    /// <summary>
    /// Number of four-byte index slots read from the device.
    /// </summary>
    public const int IndexSlotCount = 32;

    /// <summary>
    /// Macro unit storage size from the F_K16 vendor profile.
    /// </summary>
    public const int UnitStorageBytes = 1024;

    /// <summary>
    /// Creates a table from decoded macros.
    /// </summary>
    public KeytronLegacyMacroTable(IReadOnlyList<KeytronLegacyMacro> macros)
    {
        Macros = macros ?? throw new ArgumentNullException(nameof(macros));
    }

    /// <summary>
    /// Decoded macro slots.
    /// </summary>
    public IReadOnlyList<KeytronLegacyMacro> Macros { get; }

    /// <summary>
    /// Builds the 128-byte index table. Each slot stores start unit and length
    /// as little-endian 16-bit values.
    /// </summary>
    public byte[] ToIndexBytes()
    {
        var bytes = new byte[IndexSlotCount * 4];
        foreach (var macro in Macros)
        {
            if (macro.Index is < 0 or >= IndexSlotCount)
            {
                throw new ArgumentOutOfRangeException(nameof(macro.Index));
            }

            var offset = macro.Index * 4;
            bytes[offset] = (byte)macro.StartUnit;
            bytes[offset + 1] = (byte)(macro.StartUnit >> 8);
            bytes[offset + 2] = (byte)macro.Events.Count;
            bytes[offset + 3] = (byte)(macro.Events.Count >> 8);
        }

        return bytes;
    }

    /// <summary>
    /// Builds the packed unit table.
    /// </summary>
    public byte[] ToUnitBytes()
    {
        var events = Macros
            .OrderBy(macro => macro.StartUnit)
            .SelectMany(macro => macro.Events)
            .ToArray();
        var bytes = new byte[checked(events.Length * 4)];
        for (var index = 0; index < events.Length; index++)
        {
            events[index].ToByteArray().CopyTo(bytes, index * 4);
        }

        return bytes;
    }

    /// <summary>
    /// Packs macros into contiguous unit slots.
    /// </summary>
    public static KeytronLegacyMacroTable Pack(IReadOnlyList<IReadOnlyList<KeytronLegacyMacroEvent>> macros)
    {
        ArgumentNullException.ThrowIfNull(macros);
        if (macros.Count > IndexSlotCount)
        {
            throw new ArgumentOutOfRangeException(nameof(macros));
        }

        var packed = new List<KeytronLegacyMacro>(macros.Count);
        ushort start = 0;
        for (var index = 0; index < macros.Count; index++)
        {
            var events = macros[index] ?? [];
            packed.Add(new KeytronLegacyMacro(index, start, events));
            start = checked((ushort)(start + events.Count));
        }

        if (start * 4 > UnitStorageBytes)
        {
            throw new InvalidOperationException(
                $"Macro units exceed the {UnitStorageBytes}-byte factory store.");
        }

        return new KeytronLegacyMacroTable(packed);
    }
}
