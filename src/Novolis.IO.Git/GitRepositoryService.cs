namespace Novolis.IO.Git;

/// <summary>Git repository helper for status, history, stash, branches, and forest chorus ops.</summary>
public sealed class GitRepositoryService
{
    readonly IGitProcessRunner _runner;
    readonly GitRepositoryCommands _commands;
    readonly GitRepositoryPassWorkflow _passWorkflow;
    readonly GitRepositoryOperations _operations;
    readonly GitRepositoryMatrixBuilder _matrix;
    readonly string _passStoreRelativePath;

    /// <summary>Creates a service.</summary>
    /// <param name="runner">Git process runner.</param>
    /// <param name="passStoreRelativePath">Relative path for pass metadata JSON (default <c>.novolis/git-passes.json</c>).</param>
    public GitRepositoryService(IGitProcessRunner? runner = null, string? passStoreRelativePath = null)
    {
        _runner = runner ?? new ProcessGitRunner();
        _commands = new GitRepositoryCommands(_runner);
        _passStoreRelativePath = string.IsNullOrWhiteSpace(passStoreRelativePath)
            ? Path.Combine(".novolis", "git-passes.json")
            : passStoreRelativePath;
        _passWorkflow = new GitRepositoryPassWorkflow(_commands, _passStoreRelativePath);
        _operations = new GitRepositoryOperations(_commands);
        _matrix = new GitRepositoryMatrixBuilder(_commands, _operations, _passStoreRelativePath);
    }

    /// <summary>Underlying process runner (for forest batch sharing).</summary>
    public IGitProcessRunner Runner => _runner;

    /// <summary>Reads repository status (full: last commit + pass store).</summary>
    public GitStatus GetStatus(string repoRoot) => GetStatus(repoRoot, lite: false);

    /// <summary>
    /// Reads repository status. When <paramref name="lite"/> is true, uses a single
    /// <c>git status -b --porcelain</c> and skips last-commit / pass metadata (matrix-friendly).
    /// </summary>
    public GitStatus GetStatus(string repoRoot, bool lite) =>
        _commands.GetStatus(repoRoot, lite, _passStoreRelativePath);

    /// <summary>Stages, commits, and optionally pushes a checkpoint.</summary>
    public GitOperationResult Checkpoint(string repoRoot, string message, CheckpointOptions? options = null) =>
        _passWorkflow.Checkpoint(repoRoot, message, options);

    /// <summary>Starts a named pass branch and records it in the pass store.</summary>
    public GitOperationResult PassStart(string repoRoot) => _passWorkflow.PassStart(repoRoot);

    /// <summary>Merges the active pass into the default branch.</summary>
    public GitOperationResult PassFinish(string repoRoot) => _passWorkflow.PassFinish(repoRoot);

    /// <summary>Creates and pushes an annotated-style lightweight tag on the default branch.</summary>
    public GitOperationResult CreateRevisionTag(string repoRoot, string tag) =>
        _passWorkflow.CreateRevisionTag(repoRoot, tag);

    /// <summary>Fetches from remote (no merge).</summary>
    public GitOperationResult Fetch(string repoRoot, string remote = "origin") =>
        _operations.Fetch(repoRoot, remote);

    /// <summary>Pulls with ff-only by default.</summary>
    public GitOperationResult PullFfOnly(string repoRoot, PullOptions? options = null) =>
        _operations.PullFfOnly(repoRoot, options);

    /// <summary>Pushes current branch (force only when options say so).</summary>
    public GitOperationResult Push(string repoRoot, PushOptions? options = null) =>
        _operations.Push(repoRoot, options);

    /// <summary>Lists local branches, remotes, and tags.</summary>
    public BranchList ListBranches(string repoRoot) => _operations.ListBranches(repoRoot);

    /// <summary>Checks out an existing branch or ref.</summary>
    public GitOperationResult Checkout(string repoRoot, string refName) =>
        _operations.Checkout(repoRoot, refName);

    /// <summary>Creates a branch (optionally from base) and checks it out by default.</summary>
    public GitOperationResult CreateBranch(string repoRoot, CreateBranchOptions options) =>
        _operations.CreateBranch(repoRoot, options);

    /// <summary>Parses porcelain into staged / unstaged / untracked groups.</summary>
    public WorkingTreeStatus GetWorkingTree(string repoRoot) => _operations.GetWorkingTree(repoRoot);

    /// <summary>Reads a commit log.</summary>
    public IReadOnlyList<CommitInfo> GetCommitLog(string repoRoot, CommitLogOptions? options = null) =>
        _operations.GetCommitLog(repoRoot, options);

    /// <summary>Commit detail with name-status summary.</summary>
    public CommitDetail GetCommitDetail(string repoRoot, string sha) => _operations.GetCommitDetail(repoRoot, sha);

    /// <summary>Unified diff for a commit (vs first parent) or working tree when sha is null.</summary>
    public DiffDocument GetDiff(string repoRoot, string? sha = null) => _operations.GetDiff(repoRoot, sha);

    /// <summary>Lists stashes.</summary>
    public IReadOnlyList<StashEntry> ListStashes(string repoRoot) => _operations.ListStashes(repoRoot);

    /// <summary>Creates a stash.</summary>
    public GitOperationResult StashPush(string repoRoot, string? message = null) =>
        _operations.StashPush(repoRoot, message);

    /// <summary>Applies a stash without dropping.</summary>
    public GitOperationResult StashApply(string repoRoot, int index = 0) =>
        _operations.StashApply(repoRoot, index);

    /// <summary>Pops a stash.</summary>
    public GitOperationResult StashPop(string repoRoot, int index = 0) =>
        _operations.StashPop(repoRoot, index);

    /// <summary>Drops a stash.</summary>
    public GitOperationResult StashDrop(string repoRoot, int index = 0) =>
        _operations.StashDrop(repoRoot, index);

    /// <summary>Builds a commit graph model for UI / JSON.</summary>
    public CommitGraphModel GetCommitGraph(string repoRoot, CommitGraphOptions? options = null) =>
        _operations.GetCommitGraph(repoRoot, options);

    /// <summary>Builds a status matrix (parallel git probes; safe to call off the UI thread).</summary>
    public GitStatusMatrix GetStatusMatrix(
        MultiGitRepositoryWorkspace forest,
        RepoFilter? filter = null,
        RepoStateStore? state = null,
        bool includeStashCount = true,
        int parallel = 8) =>
        _matrix.GetStatusMatrix(forest, filter, state, includeStashCount, parallel);

    /// <summary>Async status matrix with bounded parallelism.</summary>
    public Task<GitStatusMatrix> GetStatusMatrixAsync(
        MultiGitRepositoryWorkspace forest,
        RepoFilter? filter = null,
        RepoStateStore? state = null,
        bool includeStashCount = true,
        int parallel = 8,
        bool liteStatus = true,
        CancellationToken cancellationToken = default) =>
        _matrix.GetStatusMatrixAsync(
            forest,
            filter,
            state,
            includeStashCount,
            parallel,
            liteStatus,
            cancellationToken);

    internal string DetectDefaultBranch(string repoRoot) => _commands.DetectDefaultBranch(repoRoot);

    internal static (int ahead, int behind) ParseAheadBehind(string line) =>
        GitPorcelainStatusParser.ParseAheadBehind(line);

    internal void EnsureGitRepo(string repoRoot) => _commands.EnsureGitRepo(repoRoot);

    internal string RunText(string repoRoot, params string[] args) => _commands.RunText(repoRoot, args);

    internal GitProcessResult Run(string repoRoot, params string[] args) => _commands.Run(repoRoot, args);
}