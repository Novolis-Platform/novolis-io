namespace Novolis.IO.Maps;

/// <summary>Translates a keyboard command into an enabled host action and its camera delta.</summary>
public readonly record struct MapKeyboardPlan
{
    const double PanStep = 80;

    MapKeyboardPlan(MapKeyboardAction action, double zoomDelta = 0, double x = 0, double y = 0)
    {
        Action = action;
        ZoomDelta = zoomDelta;
        PanX = x;
        PanY = y;
    }

    /// <summary>The action to apply.</summary>
    public MapKeyboardAction Action { get; }
    /// <summary>Change in zoom levels.</summary>
    public double ZoomDelta { get; }
    /// <summary>Horizontal translation in viewport pixels.</summary>
    public double PanX { get; }
    /// <summary>Vertical translation in viewport pixels.</summary>
    public double PanY { get; }

    /// <summary>Resolves command capability checks, leaving host effects to the caller.</summary>
    public static MapKeyboardPlan Interpret(
        MapKeyboardCommand command, MapInteractionOptions options, bool isDrawing) =>
        command switch
        {
            MapKeyboardCommand.CopyCoordinate when options.EnableClipboardShortcuts =>
                new(MapKeyboardAction.CopyCoordinate),
            MapKeyboardCommand.CopyJson when options.EnableClipboardShortcuts =>
                new(MapKeyboardAction.CopyJson),
            MapKeyboardCommand.ZoomIn when options.EnableKeyboardNavigation =>
                new(MapKeyboardAction.Zoom, zoomDelta: 1),
            MapKeyboardCommand.ZoomOut when options.EnableKeyboardNavigation =>
                new(MapKeyboardAction.Zoom, zoomDelta: -1),
            MapKeyboardCommand.PanLeft when options.EnableKeyboardNavigation =>
                new(MapKeyboardAction.Pan, x: PanStep),
            MapKeyboardCommand.PanRight when options.EnableKeyboardNavigation =>
                new(MapKeyboardAction.Pan, x: -PanStep),
            MapKeyboardCommand.PanUp when options.EnableKeyboardNavigation =>
                new(MapKeyboardAction.Pan, y: PanStep),
            MapKeyboardCommand.PanDown when options.EnableKeyboardNavigation =>
                new(MapKeyboardAction.Pan, y: -PanStep),
            MapKeyboardCommand.CompleteDrawing when options.EnableDrawing =>
                new(MapKeyboardAction.CompleteDrawing),
            MapKeyboardCommand.CancelDrawing when options.EnableDrawing && isDrawing =>
                new(MapKeyboardAction.CancelDrawing),
            MapKeyboardCommand.EraseSelectedOverlay when options.EnableOverlayErasure =>
                new(MapKeyboardAction.EraseSelectedOverlay),
            _ => default,
        };
}
