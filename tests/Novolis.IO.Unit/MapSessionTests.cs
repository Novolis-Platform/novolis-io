using Novolis.IO.Maps;
using Novolis.Math.Geometry;

namespace Novolis.IO.Unit;

public sealed class MapSessionTests
{
    static readonly GeoCoordinate Origin = new(0, 0);
    static readonly GeoCoordinate Edge = new(1, 1);
    static readonly GeoCoordinate NewEdge = new(2, 2);

    [Test]
    public async Task Drawing_session_completes_points_immediately_and_cancels_without_a_result()
    {
        var session = new MapDrawingSession();
        await Assert.That(session.AddPoint(Origin, out _)).IsFalse();

        session.Begin(GeoDrawingKind.Point);
        await Assert.That(session.AddPoint(Origin, out var point)).IsTrue();
        await Assert.That(point?.Points.Single()).IsEqualTo(Origin);
        await Assert.That(session.Kind).IsNull();
        await Assert.That(session.Points.Count).IsEqualTo(0);

        session.Begin(GeoDrawingKind.Polygon);
        session.AddPoint(Origin, out _);
        session.AddPoint(Edge, out _);
        await Assert.That(session.Complete()).IsNull();
        await Assert.That(session.Points.Count).IsEqualTo(2);
        await Assert.That(session.Cancel()).IsTrue();
        await Assert.That(session.Cancel()).IsFalse();
    }

    [Test]
    public async Task Circle_and_rectangle_replace_the_second_vertex()
    {
        var session = new MapDrawingSession();
        foreach (var kind in new[] { GeoDrawingKind.Circle, GeoDrawingKind.Rectangle })
        {
            session.Begin(kind);
            session.AddPoint(Origin, out _);
            session.AddPoint(Edge, out _);
            session.AddPoint(NewEdge, out _);
            var drawing = session.Complete()!;

            await Assert.That(drawing.Points.SequenceEqual([Origin, NewEdge])).IsTrue();
            await Assert.That(session.Points.Count).IsEqualTo(0);
        }
    }

    [Test]
    public async Task Keyboard_plan_preserves_capabilities_and_screen_translation()
    {
        foreach (var command in Enum.GetValues<MapKeyboardCommand>())
        {
            await Assert.That(MapKeyboardPlan.Interpret(command, MapInteractionOptions.Disabled, true).Action)
                .IsEqualTo(MapKeyboardAction.Rejected);
        }

        var options = new MapInteractionOptions
        {
            EnableKeyboardNavigation = true,
            EnableDrawing = true,
            EnableClipboardShortcuts = true,
            EnableOverlayErasure = true,
        };
        foreach (var (command, x, y) in new[]
                 {
                     (MapKeyboardCommand.PanLeft, 80d, 0d),
                     (MapKeyboardCommand.PanRight, -80d, 0d),
                     (MapKeyboardCommand.PanUp, 0d, 80d),
                     (MapKeyboardCommand.PanDown, 0d, -80d),
                 })
        {
            var plan = MapKeyboardPlan.Interpret(command, options, false);
            await Assert.That((plan.Action, plan.PanX, plan.PanY)).IsEqualTo((MapKeyboardAction.Pan, x, y));
        }

        await Assert.That(MapKeyboardPlan.Interpret(MapKeyboardCommand.ZoomIn, options, false).ZoomDelta)
            .IsEqualTo(1d);
        await Assert.That(MapKeyboardPlan.Interpret(MapKeyboardCommand.ZoomOut, options, false).ZoomDelta)
            .IsEqualTo(-1d);
        await Assert.That(MapKeyboardPlan.Interpret(MapKeyboardCommand.CancelDrawing, options, false).Action)
            .IsEqualTo(MapKeyboardAction.Rejected);
        await Assert.That(MapKeyboardPlan.Interpret(MapKeyboardCommand.CancelDrawing, options, true).Action)
            .IsEqualTo(MapKeyboardAction.CancelDrawing);
    }

    [Test]
    public async Task Catalog_resolves_by_family_and_reports_empty_geometry()
    {
        var marker = new TestOverlay("shared", Origin);
        TestOverlay[] markers = [marker];
        TestOverlay[] tracks = [new("shared", Edge), new("empty", null)];
        await Assert.That(MapOverlayCatalog.TryResolve(
            new(MapOverlayKind.Marker, "shared"), markers, null, tracks, null, out var position, out var selected))
            .IsTrue();
        await Assert.That(ReferenceEquals(selected, marker)).IsTrue();
        await Assert.That(position).IsEqualTo(Origin);

        await Assert.That(MapOverlayCatalog.TryResolve(
            new(MapOverlayKind.Track, "shared"), markers, null, tracks, null, out position, out selected))
            .IsTrue();
        await Assert.That(position).IsEqualTo(Edge);
        await Assert.That(selected).IsNull();
        await Assert.That(MapOverlayCatalog.TryResolve(
            new(MapOverlayKind.Track, "empty"), markers, null, tracks, null, out _, out _)).IsFalse();
    }

    [Test]
    public async Task Cache_evicts_least_recent_nonvisible_tiles_then_oldest_visible_if_needed()
    {
        var cache = new MapTileCache<string>(2);
        MapTileKey visible = new(0, 0, 0);
        MapTileKey recentlyUsed = new(1, 0, 0);
        MapTileKey unused = new(1, 1, 0);
        cache.Store(visible, "visible");
        cache.Store(recentlyUsed, "recent");
        cache.Store(unused, "unused");
        cache.Touch(recentlyUsed);

        var evicted = cache.Trim([visible]).Single();
        await Assert.That(evicted.Key).IsEqualTo(unused);
        await Assert.That(evicted.Value).IsEqualTo("unused");
        await Assert.That(cache.TryGetValue(recentlyUsed, out var kept)).IsTrue();
        await Assert.That(kept).IsEqualTo("recent");

        cache.Store(unused, "new");
        await Assert.That(cache.Trim([visible, recentlyUsed, unused]).Single().Key).IsEqualTo(visible);
        await Assert.That(cache.ContainsKey(visible)).IsFalse();
    }

    sealed record TestOverlay(string Id, GeoCoordinate? SelectionAnchor) : IMapOverlay;
}
