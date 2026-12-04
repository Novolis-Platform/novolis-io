using Novolis.Math.Geometry;

namespace Novolis.IO.Maps;

/// <summary>Resolves the current selection against host-owned overlay lists.</summary>
public static class MapOverlayCatalog
{
    /// <summary>Finds the first overlay with the given family and identifier.</summary>
    public static bool TryResolve<TMarker>(
        MapOverlayKey key,
        IReadOnlyList<TMarker>? markers,
        IReadOnlyList<IMapOverlay>? circles,
        IReadOnlyList<IMapOverlay>? tracks,
        IReadOnlyList<IMapOverlay>? polygons,
        out GeoCoordinate coordinate,
        out TMarker? marker)
        where TMarker : class, IMapOverlay
    {
        marker = null;
        if (key.Kind == MapOverlayKind.Marker)
        {
            marker = markers?.FirstOrDefault(item => item.Id == key.Id);
            return TryGetAnchor(marker, out coordinate);
        }

        var overlays = key.Kind switch
        {
            MapOverlayKind.Circle => circles,
            MapOverlayKind.Track => tracks,
            MapOverlayKind.Polygon => polygons,
            _ => null,
        };
        return TryGetAnchor(overlays?.FirstOrDefault(item => item.Id == key.Id), out coordinate);
    }

    static bool TryGetAnchor(IMapOverlay? overlay, out GeoCoordinate coordinate)
    {
        var anchor = overlay?.SelectionAnchor;
        coordinate = anchor.GetValueOrDefault();
        return anchor.HasValue;
    }
}
