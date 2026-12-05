namespace Novolis.IO.Git;

internal static class CommitGraphLaneBuilder
{
    public static CommitLane[] Build(IReadOnlyList<CommitNode> nodes, IReadOnlyList<TipRef> tipRefs, int laneCount) =>
        Enumerable.Range(0, laneCount)
            .Select(i => new CommitLane
            {
                Index = i,
                TipName = FindLaneTipName(nodes, tipRefs, i),
            })
            .ToArray();

    private static string? FindLaneTipName(IReadOnlyList<CommitNode> nodes, IReadOnlyList<TipRef> tipRefs, int lane) =>
        tipRefs.FirstOrDefault(t =>
            t.Sha is not null
            && nodes.Any(n => n.Lane == lane && n.Row == 0
                && (n.Sha.StartsWith(t.Sha, StringComparison.OrdinalIgnoreCase)
                    || t.Sha.StartsWith(n.ShortSha, StringComparison.OrdinalIgnoreCase))))?.Name;
}