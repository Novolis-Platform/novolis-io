using System.Diagnostics.CodeAnalysis;

namespace Novolis.IO.Maps;

/// <summary>Tracks decoded tiles by recency; the host manages their lifetimes and thread access.</summary>
public sealed class MapTileCache<TImage> where TImage : notnull
{
    readonly Dictionary<MapTileKey, (TImage Image, long LastUse)> _tiles = [];
    readonly int _capacity;
    long _clock;

    /// <summary>Creates a cache with the given retained tile limit.</summary>
    public MapTileCache(int capacity = 128)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _capacity = capacity;
    }

    /// <summary>Enumerates the currently cached tiles.</summary>
    public IEnumerable<TImage> Values => _tiles.Values.Select(entry => entry.Image);

    /// <summary>Reports whether the key is cached, without changing its recency.</summary>
    public bool ContainsKey(MapTileKey key) => _tiles.ContainsKey(key);

    /// <summary>Finds a tile without changing its recency.</summary>
    public bool TryGetValue(MapTileKey key, [MaybeNullWhen(false)] out TImage image)
    {
        if (_tiles.TryGetValue(key, out var entry))
        {
            image = entry.Image;
            return true;
        }

        image = default;
        return false;
    }

    /// <summary>Stores or replaces a tile and marks it as recently used.</summary>
    public void Store(MapTileKey key, TImage image) => _tiles[key] = (image, ++_clock);

    /// <summary>Marks an existing tile as recently used.</summary>
    public void Touch(MapTileKey key)
    {
        if (TryGetValue(key, out var image))
            Store(key, image);
    }

    /// <summary>Removes the given tile, returning it for host cleanup.</summary>
    public bool Remove(MapTileKey key, [MaybeNullWhen(false)] out TImage image)
    {
        if (_tiles.Remove(key, out var removed))
        {
            image = removed.Image;
            return true;
        }

        image = default;
        return false;
    }

    /// <summary>Forgets all entries. The host remains responsible for cleanup.</summary>
    public void Clear() => _tiles.Clear();

    /// <summary>Removes excess tiles as results are enumerated, preferring to retain visible keys.</summary>
    public IEnumerable<KeyValuePair<MapTileKey, TImage>> Trim(IReadOnlyCollection<MapTileKey> visibleKeys)
    {
        var excess = _tiles.Count - _capacity;
        if (excess <= 0)
            yield break;

        var visible = visibleKeys.ToHashSet();
        var victims = _tiles
            .OrderBy(item => visible.Contains(item.Key))
            .ThenBy(item => item.Value.LastUse)
            .Take(excess)
            .Select(item => item.Key)
            .ToArray();

        foreach (var key in victims)
        {
            if (Remove(key, out var image))
                yield return new(key, image);
        }
    }
}
