namespace Novolis.IO.Git;

/// <summary>Assigns lanes and geometry for a commit list (Avalonia-free).</summary>
public static class CommitGraphBuilder
{
    /// <summary>Builds a graph from commits (newest first) and tip refs.</summary>
    public static CommitGraphModel Build(
        IReadOnlyList<CommitInfo> commits,
        IReadOnlyList<TipRef>? tipRefs = null,
        CommitGraphOptions? options = null)
    {
        options ??= new CommitGraphOptions();
        tipRefs ??= [];
        if (commits.Count == 0)
            return new CommitGraphModel { TipRefs = tipRefs };

        var state = new CommitGraphBuildState();
        for (var row = 0; row < commits.Count; row++)
            state.AddRow(commits[row], row, options);

        var lanes = CommitGraphLaneBuilder.Build(state.Nodes, tipRefs, state.LaneCount);
        var anchoredTips = CommitGraphTipMatcher.AnchoredTips(tipRefs, state.Nodes);
        return new CommitGraphModel
        {
            Nodes = state.Nodes,
            Edges = state.Edges.ToList(),
            Lanes = lanes,
            TipRefs = anchoredTips.Length > 0 ? anchoredTips : tipRefs,
        };
    }
}
