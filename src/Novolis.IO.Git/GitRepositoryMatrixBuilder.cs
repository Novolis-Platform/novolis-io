namespace Novolis.IO.Git;

internal sealed class GitRepositoryMatrixBuilder
{
    private readonly GitRepositoryCommands _commands;
    private readonly GitRepositoryOperations _operations;
    private readonly string _passStoreRelativePath;

    public GitRepositoryMatrixBuilder(
        GitRepositoryCommands commands,
        GitRepositoryOperations operations,
        string passStoreRelativePath)
    {
        _commands = commands;
        _operations = operations;
        _passStoreRelativePath = passStoreRelativePath;
    }

    public GitStatusMatrix GetStatusMatrix(
        MultiGitRepositoryWorkspace forest,
        RepoFilter? filter = null,
        RepoStateStore? state = null,
        bool includeStashCount = true,
        int parallel = 8) =>
        GetStatusMatrixAsync(forest, filter, state, includeStashCount, parallel, liteStatus: true)
            .ConfigureAwait(false)
            .GetAwaiter()
            .GetResult();

    public async Task<GitStatusMatrix> GetStatusMatrixAsync(
        MultiGitRepositoryWorkspace forest,
        RepoFilter? filter = null,
        RepoStateStore? state = null,
        bool includeStashCount = true,
        int parallel = 8,
        bool liteStatus = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(forest);
        await Task.Yield();
        var root = Path.GetFullPath(forest.Root.FullName);
        state ??= await Task.Run(() => RepoStateStore.Load(root), cancellationToken).ConfigureAwait(false);
        var context = new MatrixProbeContext(filter, state, includeStashCount, liteStatus);
        var bag = await ProbeReposAsync(forest.Select(filter).Members, parallel, context, cancellationToken).ConfigureAwait(false);
        return BuildMatrix(root, bag);
    }

    private async Task<System.Collections.Concurrent.ConcurrentBag<RepoStatusRow>> ProbeReposAsync(
        IEnumerable<GitRepositoryWorkspace> repos,
        int parallel,
        MatrixProbeContext context,
        CancellationToken cancellationToken)
    {
        var degree = Math.Clamp(parallel, 1, 32);
        var bag = new System.Collections.Concurrent.ConcurrentBag<RepoStatusRow>();
        await Parallel.ForEachAsync(
            repos,
            new ParallelOptions { MaxDegreeOfParallelism = degree, CancellationToken = cancellationToken },
            (repo, _) =>
            {
                var row = ProbeOneRepo(repo, context);
                if (row is not null)
                    bag.Add(row);
                return ValueTask.CompletedTask;
            }).ConfigureAwait(false);
        return bag;
    }

    private RepoStatusRow? ProbeOneRepo(GitRepositoryWorkspace repo, MatrixProbeContext context)
    {
        var path = repo.Root.FullName;
        try
        {
            var status = _commands.GetStatus(path, context.LiteStatus, _passStoreRelativePath);
            if (!context.MatchesFilter(status))
                return null;

            var stashCount = context.IncludeStashCount ? _operations.ListStashes(path).Count : 0;
            return new RepoStatusRow
            {
                Repo = repo,
                Status = status,
                StashCount = stashCount,
                LastFetchAt = context.State.GetLastFetch(repo.RepositoryName),
            };
        }
        catch (Exception ex)
        {
            return new RepoStatusRow
            {
                Repo = repo,
                Error = ex.Message,
                LastFetchAt = context.State.GetLastFetch(repo.RepositoryName),
            };
        }
    }

    private static GitStatusMatrix BuildMatrix(
        string root,
        System.Collections.Concurrent.ConcurrentBag<RepoStatusRow> bag)
    {
        var rows = bag.OrderBy(r => r.Repo.RepositoryName, StringComparer.OrdinalIgnoreCase).ToArray();
        return new GitStatusMatrix
        {
            Root = root,
            FetchedAt = DateTimeOffset.UtcNow,
            Repos = rows,
            Summary = new GitStatusSummary
            {
                Total = rows.Length,
                Git = rows.Count(r => r.Status is not null),
                Dirty = rows.Count(r => r.Status?.Dirty == true),
                Behind = rows.Count(r => (r.Status?.Behind ?? 0) > 0),
                Ahead = rows.Count(r => (r.Status?.Ahead ?? 0) > 0),
            },
        };
    }

    private sealed class MatrixProbeContext
    {
        public MatrixProbeContext(RepoFilter? filter, RepoStateStore state, bool includeStashCount, bool liteStatus)
        {
            Filter = filter;
            State = state;
            IncludeStashCount = includeStashCount;
            LiteStatus = liteStatus;
        }

        public RepoFilter? Filter { get; }
        public RepoStateStore State { get; }
        public bool IncludeStashCount { get; }
        public bool LiteStatus { get; }

        public bool MatchesFilter(GitStatus status)
        {
            var filter = Filter;
            if (filter?.Dirty is true && !status.Dirty)
                return false;
            if (filter?.Dirty is false && status.Dirty)
                return false;
            if (filter?.Behind is true && status.Behind <= 0)
                return false;
            if (filter?.Ahead is true && status.Ahead <= 0)
                return false;
            if (!string.IsNullOrWhiteSpace(filter?.OnBranch)
                && !string.Equals(status.Branch, filter.OnBranch, StringComparison.Ordinal))
                return false;
            return true;
        }
    }
}