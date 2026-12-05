namespace Novolis.IO.Git;

internal sealed class CommitGraphBuildState
{
    private readonly Dictionary<string, int> _laneOf = new(StringComparer.OrdinalIgnoreCase);
    private int _nextLane;

    public IReadOnlyList<CommitEdge> Edges { get; } = new List<CommitEdge>();
    public List<CommitNode> Nodes { get; } = [];

    private List<CommitEdge> MutableEdges => (List<CommitEdge>)Edges;

    public void AddRow(CommitInfo commit, int row, CommitGraphOptions options)
    {
        var lane = ResolveLane(commit.Sha);
        var parents = SelectParents(commit, options);
        AppendParentEdges(commit, parents, lane);
        Nodes.Add(CreateNode(commit, lane, row, options));
    }

    private int ResolveLane(string sha)
    {
        if (_laneOf.TryGetValue(sha, out var lane))
            return lane;

        lane = _nextLane++;
        _laneOf[sha] = lane;
        return lane;
    }

    private static IReadOnlyList<string> SelectParents(CommitInfo commit, CommitGraphOptions options)
    {
        var parents = commit.Parents;
        if (options.FirstParent && parents.Count > 0)
            return [parents[0]];
        return parents;
    }

    private void AppendParentEdges(CommitInfo commit, IReadOnlyList<string> parents, int lane)
    {
        for (var pi = 0; pi < parents.Count; pi++)
        {
            var parent = parents[pi];
            var parentLane = ResolveParentLane(parent, pi, lane);
            MutableEdges.Add(new CommitEdge
            {
                From = commit.Sha,
                To = parent,
                Kind = pi == 0 ? CommitEdgeKind.Parent : CommitEdgeKind.Merge,
                FromLane = lane,
                ToLane = parentLane,
            });
        }
    }

    private int ResolveParentLane(string parent, int parentIndex, int lane)
    {
        if (parentIndex == 0)
        {
            _laneOf[parent] = lane;
            return lane;
        }

        if (_laneOf.TryGetValue(parent, out var parentLane))
            return parentLane;

        parentLane = _nextLane++;
        _laneOf[parent] = parentLane;
        return parentLane;
    }

    private static CommitNode CreateNode(CommitInfo commit, int lane, int row, CommitGraphOptions options) =>
        new()
        {
            Sha = commit.Sha,
            ShortSha = commit.ShortSha,
            Subject = commit.Subject,
            AuthorName = commit.AuthorName,
            AuthorAt = commit.AuthorAt,
            Parents = commit.Parents,
            Lane = lane,
            Row = row,
            X = lane * options.LaneWidth,
            Y = row * options.RowHeight,
            IsMerge = commit.Parents.Count > 1,
        };

    public int LaneCount => Math.Max(1, _nextLane);
}