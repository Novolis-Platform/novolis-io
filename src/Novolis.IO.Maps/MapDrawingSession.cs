using Novolis.Math.Geometry;

namespace Novolis.IO.Maps;

/// <summary>Tracks the vertices of a drawing until it is completed or cancelled.</summary>
public sealed class MapDrawingSession
{
    readonly List<GeoCoordinate> _points = [];

    /// <summary>Active drawing kind, if any.</summary>
    public GeoDrawingKind? Kind { get; private set; }

    /// <summary>Vertices currently in the drawing.</summary>
    public IReadOnlyList<GeoCoordinate> Points => _points;

    /// <summary>Starts a drawing, discarding any previous draft.</summary>
    public void Begin(GeoDrawingKind kind)
    {
        Kind = kind;
        _points.Clear();
    }

    /// <summary>Adds a vertex. A point drawing completes immediately.</summary>
    public bool AddPoint(GeoCoordinate coordinate, out GeoDrawing? completed)
    {
        completed = null;
        if (Kind is not { } kind)
            return false;

        if (kind is GeoDrawingKind.Circle or GeoDrawingKind.Rectangle && _points.Count == 2)
            _points[1] = coordinate;
        else
            _points.Add(coordinate);

        if (kind == GeoDrawingKind.Point)
            completed = Complete();
        return true;
    }

    /// <summary>Completes the drawing if it has enough vertices.</summary>
    public GeoDrawing? Complete()
    {
        if (Kind is not { } kind || !GeoDrawing.HasEnoughPoints(kind, _points.Count))
            return null;

        var drawing = new GeoDrawing(kind, _points);
        Cancel();
        return drawing;
    }

    /// <summary>Discards the draft and reports whether a drawing was active.</summary>
    public bool Cancel()
    {
        if (Kind is null)
            return false;

        Kind = null;
        _points.Clear();
        return true;
    }
}
