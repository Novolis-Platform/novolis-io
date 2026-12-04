namespace Novolis.IO.Maps;

/// <summary>Host action selected by a map keyboard command.</summary>
public enum MapKeyboardAction
{
    /// <summary>The command is unknown or disabled.</summary>
    Rejected,
    /// <summary>Copy the selected coordinate as text.</summary>
    CopyCoordinate,
    /// <summary>Copy the selected coordinate as JSON.</summary>
    CopyJson,
    /// <summary>Change zoom around the viewport center.</summary>
    Zoom,
    /// <summary>Translate the map in screen pixels.</summary>
    Pan,
    /// <summary>Complete the active drawing.</summary>
    CompleteDrawing,
    /// <summary>Cancel the active drawing.</summary>
    CancelDrawing,
    /// <summary>Request erasure of the selected overlay.</summary>
    EraseSelectedOverlay,
}
