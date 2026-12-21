namespace Novolis.IO.ConnectedDevices;

/// <summary>
/// Named lighting effects exposed by the FeiMa F_K16 vendor profile.
/// </summary>
public enum KeytronLegacyLedEffectMode : byte
{
    /// <summary>Constant color.</summary>
    AlwaysOn = 0,

    /// <summary>Breathing animation.</summary>
    Breath = 1,

    /// <summary>Lights a key when it is pressed.</summary>
    Trigger = 2,

    /// <summary>Cycles hues.</summary>
    ColorLoop = 3,

    /// <summary>Uses the per-key LED map.</summary>
    Custom = 4,

    /// <summary>Reacts to audio.</summary>
    Music = 5,

    /// <summary>Turns the LEDs off.</summary>
    Off = 6,
}
