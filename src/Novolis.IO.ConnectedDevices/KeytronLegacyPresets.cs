namespace Novolis.IO.ConnectedDevices;

/// <summary>
/// Useful mappings for the exact factory-firmware 4×4 Keytron.
/// </summary>
public static class KeytronLegacyPresets
{
    /// <summary>
    /// Creates a safe 25-slot test map for 16 keys and three knobs.
    /// </summary>
    /// <remarks>
    /// The first twelve keys become F13–F24, avoiding ordinary text entry and
    /// application shortcuts. The remaining four keys and every knob action
    /// use consumer/media controls only. Knob direction is intentionally
    /// swapped from the attached unit's inverted volume behavior: clockwise
    /// is volume down and counter-clockwise is volume up. No firmware-update
    /// or reset action is included.
    /// </remarks>
    public static IReadOnlyList<KeytronLegacyAction> CreateUsefulMap()
    {
        var actions = new List<KeytronLegacyAction>(25);

        for (var usage = 0x68; usage <= 0x73; usage++)
        {
            actions.Add(KeytronLegacyAction.Keyboard(0, (byte)usage));
        }

        // Keys 13–16: consumer controls rather than keyboard shortcuts.
        actions.Add(KeytronLegacyAction.Consumer(0x00CD)); // Play/pause
        actions.Add(KeytronLegacyAction.Consumer(0x00B5)); // Next track
        actions.Add(KeytronLegacyAction.Consumer(0x00B6)); // Previous track
        actions.Add(KeytronLegacyAction.Consumer(0x00E2)); // Mute

        actions.AddRange(CreateMediaKnobMap());
        return actions;
    }

    /// <summary>
    /// Creates a 25-slot everyday map that types ordinary keys in apps.
    /// </summary>
    /// <remarks>
    /// The 4×4 keys become a calculator-style pad using top-row digits so the
    /// map works with Num Lock off: 7 8 9 /, 4 5 6 -, 1 2 3 +, 0 . Enter
    /// Backspace. Plus is Shift+=. Knobs keep the same media map as
    /// <see cref="CreateUsefulMap"/>. No firmware-update or reset action is
    /// included.
    /// </remarks>
    public static IReadOnlyList<KeytronLegacyAction> CreateEverydayMap()
    {
        var actions = new List<KeytronLegacyAction>(25)
        {
            KeytronLegacyAction.Keyboard(0, 0x24), // 7
            KeytronLegacyAction.Keyboard(0, 0x25), // 8
            KeytronLegacyAction.Keyboard(0, 0x26), // 9
            KeytronLegacyAction.Keyboard(0, 0x38), // /
            KeytronLegacyAction.Keyboard(0, 0x21), // 4
            KeytronLegacyAction.Keyboard(0, 0x22), // 5
            KeytronLegacyAction.Keyboard(0, 0x23), // 6
            KeytronLegacyAction.Keyboard(0, 0x2D), // -
            KeytronLegacyAction.Keyboard(0, 0x1E), // 1
            KeytronLegacyAction.Keyboard(0, 0x1F), // 2
            KeytronLegacyAction.Keyboard(0, 0x20), // 3
            KeytronLegacyAction.Keyboard(0x02, 0x2E), // Shift+= → +
            KeytronLegacyAction.Keyboard(0, 0x27), // 0
            KeytronLegacyAction.Keyboard(0, 0x37), // .
            KeytronLegacyAction.Keyboard(0, 0x28), // Enter
            KeytronLegacyAction.Keyboard(0, 0x2A), // Backspace
        };

        actions.AddRange(CreateMediaKnobMap());
        return actions;
    }

    private static IReadOnlyList<KeytronLegacyAction> CreateMediaKnobMap() =>
    [
        // Knob 1: play/pause, corrected volume direction.
        KeytronLegacyAction.Consumer(0x00CD),
        KeytronLegacyAction.Consumer(0x00EA),
        KeytronLegacyAction.Consumer(0x00E9),

        // Knob 2: next track and brightness.
        KeytronLegacyAction.Consumer(0x00B5),
        KeytronLegacyAction.Consumer(0x0070),
        KeytronLegacyAction.Consumer(0x006F),

        // Knob 3: consumer controls only.
        KeytronLegacyAction.Consumer(0x00E2), // Mute
        KeytronLegacyAction.Consumer(0x00B6), // Previous track
        KeytronLegacyAction.Consumer(0x00B5), // Next track
    ];
}
