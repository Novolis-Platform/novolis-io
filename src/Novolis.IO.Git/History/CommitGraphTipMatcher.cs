namespace Novolis.IO.Git;

internal static class CommitGraphTipMatcher
{
    public static TipRef[] AnchoredTips(IReadOnlyList<TipRef> tipRefs, IReadOnlyList<CommitNode> nodes) =>
        tipRefs
            .Where(t => t.Sha is not null && nodes.Any(n => MatchesTip(n, t.Sha)))
            .ToArray();

    private static bool MatchesTip(CommitNode node, string tipSha) =>
        node.Sha.StartsWith(tipSha, StringComparison.OrdinalIgnoreCase)
        || tipSha.StartsWith(node.ShortSha, StringComparison.OrdinalIgnoreCase)
        || string.Equals(node.Sha, tipSha, StringComparison.OrdinalIgnoreCase);
}