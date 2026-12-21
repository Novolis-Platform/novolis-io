namespace Novolis.IO.ConnectedDevices;

/// <summary>
/// One factory macro slot: an index record plus its event units.
/// </summary>
/// <param name="Index">Macro slot number.</param>
/// <param name="StartUnit">First unit index in the shared macro table.</param>
/// <param name="Events">Press and release events.</param>
public sealed record KeytronLegacyMacro(
    int Index,
    ushort StartUnit,
    IReadOnlyList<KeytronLegacyMacroEvent> Events)
{
    /// <summary>
    /// True when the slot has no events.
    /// </summary>
    public bool IsEmpty => Events.Count == 0;
}
