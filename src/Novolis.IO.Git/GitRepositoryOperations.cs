namespace Novolis.IO.Git;

internal sealed class GitRepositoryOperations
{
    private readonly GitRepositoryCommands _commands;

    public GitRepositoryOperations(GitRepositoryCommands commands) => _commands = commands;

    public GitOperationResult Fetch(string repoRoot, string remote = "origin")
    {
        _commands.EnsureGitRepo(repoRoot);
        var r = _commands.Run(repoRoot, "fetch", remote, "--prune");
        return r.ExitCode == 0
            ? GitOperationResult.Success("fetch", $"Fetched {remote}.")
            : GitOperationResult.Fail("fetch", r.StdErr.Trim(), r);
    }

    public GitOperationResult PullFfOnly(string repoRoot, PullOptions? options = null)
    {
        _commands.EnsureGitRepo(repoRoot);
        options ??= new PullOptions();
        var args = new List<string> { "pull", options.Remote };
        if (options.FfOnly)
            args.Add("--ff-only");
        var r = _commands.Run(repoRoot, args.ToArray());
        return r.ExitCode == 0
            ? GitOperationResult.Success("pull", "Pulled.")
            : GitOperationResult.Fail("pull", r.StdErr.Trim(), r);
    }

    public GitOperationResult Push(string repoRoot, PushOptions? options = null)
    {
        _commands.EnsureGitRepo(repoRoot);
        options ??= new PushOptions();
        var args = BuildPushArgs(repoRoot, options);
        var r = _commands.Run(repoRoot, args.ToArray());
        return r.ExitCode == 0
            ? GitOperationResult.Success("push", options.Force ? "Force-with-lease pushed." : "Pushed.")
            : GitOperationResult.Fail("push", r.StdErr.Trim(), r);
    }

    private List<string> BuildPushArgs(string repoRoot, PushOptions options)
    {
        var args = new List<string> { "push" };
        if (options.Force)
            args.Add("--force-with-lease");
        args.Add(options.Remote);
        if (!options.SetUpstream)
            return args;

        args.Add("-u");
        var branch = _commands.RunText(repoRoot, "rev-parse", "--abbrev-ref", "HEAD").Trim();
        args.Add(branch);
        return args;
    }

    public BranchList ListBranches(string repoRoot)
    {
        _commands.EnsureGitRepo(repoRoot);
        var current = _commands.RunText(repoRoot, "rev-parse", "--abbrev-ref", "HEAD").Trim();
        var local = GitRefLineParser.ParseRefLines(
            _commands.RunText(repoRoot, "for-each-ref", "--format=%(refname:short)|%(objectname:short)", "refs/heads"),
            GitRefKind.Branch);
        var remote = GitRefLineParser.ParseRefLines(
            _commands.RunText(repoRoot, "for-each-ref", "--format=%(refname:short)|%(objectname:short)", "refs/remotes"),
            GitRefKind.Remote);
        var tags = GitRefLineParser.ParseRefLines(
            _commands.RunText(repoRoot, "for-each-ref", "--format=%(refname:short)|%(objectname:short)", "refs/tags"),
            GitRefKind.Tag);
        return new BranchList { Current = current, Local = local, Remote = remote, Tags = tags };
    }

    public GitOperationResult Checkout(string repoRoot, string refName)
    {
        _commands.EnsureGitRepo(repoRoot);
        if (string.IsNullOrWhiteSpace(refName))
            return GitOperationResult.Fail("checkout", "Ref is required.");
        var r = _commands.Run(repoRoot, "checkout", refName);
        return r.ExitCode == 0
            ? GitOperationResult.Success("checkout", $"Checked out {refName}.")
            : GitOperationResult.Fail("checkout", r.StdErr.Trim(), r);
    }

    public GitOperationResult CreateBranch(string repoRoot, CreateBranchOptions options)
    {
        _commands.EnsureGitRepo(repoRoot);
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(options.Name))
            return GitOperationResult.Fail("branch", "Branch name is required.");

        var baseRef = string.IsNullOrWhiteSpace(options.BaseRef) ? "HEAD" : options.BaseRef!;
        if (options.Checkout)
        {
            var r = _commands.Run(repoRoot, "checkout", "-B", options.Name, baseRef);
            return r.ExitCode == 0
                ? GitOperationResult.Success("branch", $"Created and checked out {options.Name}.")
                : GitOperationResult.Fail("branch", r.StdErr.Trim(), r);
        }

        var create = _commands.Run(repoRoot, "branch", options.Name, baseRef);
        return create.ExitCode == 0
            ? GitOperationResult.Success("branch", $"Created {options.Name}.")
            : GitOperationResult.Fail("branch", create.StdErr.Trim(), create);
    }

    public WorkingTreeStatus GetWorkingTree(string repoRoot)
    {
        _commands.EnsureGitRepo(repoRoot);
        var porcelain = _commands.RunText(repoRoot, "status", "--porcelain").Trim();
        return WorkingTreePorcelainParser.Parse(porcelain);
    }

    public IReadOnlyList<CommitInfo> GetCommitLog(string repoRoot, CommitLogOptions? options = null)
    {
        _commands.EnsureGitRepo(repoRoot);
        options ??= new CommitLogOptions();
        var raw = _commands.RunText(repoRoot, BuildLogArgs(options).ToArray());
        return GitCommitLogParser.ParseRecords(raw);
    }

    private static List<string> BuildLogArgs(CommitLogOptions options)
    {
        var args = new List<string>
        {
            "log",
            $"-n{Math.Clamp(options.MaxCount, 1, 5000)}",
            "--format=%H%x1f%h%x1f%s%x1f%b%x1f%an%x1f%ae%x1f%aI%x1f%P%x1e",
        };
        if (options.FirstParent)
            args.Add("--first-parent");
        return args;
    }

    public CommitDetail GetCommitDetail(string repoRoot, string sha)
    {
        _commands.EnsureGitRepo(repoRoot);
        var commit = GitCommitLogParser.ParseSingleCommit(
            _commands.RunText(repoRoot, "log", "-1", "--format=%H%x1f%h%x1f%s%x1f%b%x1f%an%x1f%ae%x1f%aI%x1f%P", sha).Trim(),
            sha);
        var nameStatus = _commands.RunText(repoRoot, "diff-tree", "--no-commit-id", "--name-status", "-r", sha);
        var summary = GitCommitDiffSummary.Parse(nameStatus);
        return new CommitDetail
        {
            Commit = commit,
            FilesAdded = summary.Added,
            FilesDeleted = summary.Deleted,
            FilesModified = summary.Modified,
            Paths = summary.Paths,
        };
    }

    public DiffDocument GetDiff(string repoRoot, string? sha = null)
    {
        _commands.EnsureGitRepo(repoRoot);
        var r = string.IsNullOrWhiteSpace(sha)
            ? _commands.Run(repoRoot, "diff", "HEAD")
            : _commands.Run(repoRoot, "show", "--format=", "--unified=3", sha);

        if (r.ExitCode != 0 && string.IsNullOrWhiteSpace(r.StdOut))
            return new DiffDocument();

        return DiffParser.Parse(r.StdOut);
    }

    public IReadOnlyList<StashEntry> ListStashes(string repoRoot)
    {
        _commands.EnsureGitRepo(repoRoot);
        var raw = _commands.RunText(repoRoot, "stash", "list", "--format=%gd%x1f%gs%x1f%ci%x1f%H");
        return GitStashListParser.Parse(raw);
    }

    public GitOperationResult StashPush(string repoRoot, string? message = null)
    {
        _commands.EnsureGitRepo(repoRoot);
        var args = new List<string> { "stash", "push", "-u" };
        if (!string.IsNullOrWhiteSpace(message))
        {
            args.Add("-m");
            args.Add(message);
        }

        var r = _commands.Run(repoRoot, args.ToArray());
        return r.ExitCode == 0
            ? GitOperationResult.Success("stash push", "Stashed.")
            : GitOperationResult.Fail("stash push", r.StdErr.Trim(), r);
    }

    public GitOperationResult StashApply(string repoRoot, int index = 0)
    {
        _commands.EnsureGitRepo(repoRoot);
        var r = _commands.Run(repoRoot, "stash", "apply", $"stash@{{{index}}}");
        return r.ExitCode == 0
            ? GitOperationResult.Success("stash apply", $"Applied stash@{{{index}}}.")
            : GitOperationResult.Fail("stash apply", r.StdErr.Trim(), r);
    }

    public GitOperationResult StashPop(string repoRoot, int index = 0)
    {
        _commands.EnsureGitRepo(repoRoot);
        var r = _commands.Run(repoRoot, "stash", "pop", $"stash@{{{index}}}");
        return r.ExitCode == 0
            ? GitOperationResult.Success("stash pop", $"Popped stash@{{{index}}}.")
            : GitOperationResult.Fail("stash pop", r.StdErr.Trim(), r);
    }

    public GitOperationResult StashDrop(string repoRoot, int index = 0)
    {
        _commands.EnsureGitRepo(repoRoot);
        var r = _commands.Run(repoRoot, "stash", "drop", $"stash@{{{index}}}");
        return r.ExitCode == 0
            ? GitOperationResult.Success("stash drop", $"Dropped stash@{{{index}}}.")
            : GitOperationResult.Fail("stash drop", r.StdErr.Trim(), r);
    }

    public CommitGraphModel GetCommitGraph(string repoRoot, CommitGraphOptions? options = null)
    {
        options ??= new CommitGraphOptions();
        var commits = GetCommitLog(repoRoot, new CommitLogOptions
        {
            MaxCount = options.MaxCount,
            FirstParent = options.FirstParent,
        });
        var branches = ListBranches(repoRoot);
        var tips = new List<TipRef>();
        tips.AddRange(branches.Local);
        tips.AddRange(branches.Tags);
        return CommitGraphBuilder.Build(commits, tips, options);
    }
}