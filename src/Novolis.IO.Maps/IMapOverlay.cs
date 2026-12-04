using Novolis.Math.Geometry;

namespace Novolis.IO.Maps;

/// <summary>Geometry needed to resolve a host-owned overlay selection.</summary>
public interface IMapOverlay
{
    /// <summary>Identifier within the overlay family.</summary>
    string Id { get; }

    /// <summary>Coordinate selected with the overlay, or null if its geometry is empty.</summary>
    GeoCoordinate? SelectionAnchor { get; }
}
