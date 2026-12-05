using System.Globalization;

namespace Novolis.IO.Git;

/// <summary>Git porcelain operations (non-partial helper for <see cref="GitRepositoryService"/>).</summary>
internal sealed class GitRepositoryCommands
{
    private readonly IGitProcessRunner _runner;

    public GitRepositoryCommands(IGitProcessRunner runner) => _runner = runner;

    public GitStatus GetStatus(string repoRoot, bool lite, string passStoreRelativePath)
    {
        GitRepositoryGuards.EnsureGitRepo(_runner, repoRoot);
        var statusOut = GitRepositoryGuards.RunText(_runner, repoRoot, "status", "-b", "--porcelain").TrimEnd();
        var parsed = GitPorcelainStatusParser.ParsePorcelain(statusOut);

        string? lastAt = null;
        string? lastSha = null;
        string? lastMsg = null;
        string? activePass = null;
        if (!lite)
            PopulateFullStatus(repoRoot, passStoreRelativePath, ref lastAt, ref lastSha, ref lastMsg, ref activePass);

        return new GitStatus
        {
            Branch = parsed.Branch,
            Upstream = parsed.Upstream,
            Ahead = parsed.Ahead,
            Behind = parsed.Behind,
            Dirty = parsed.DirtyFiles.Count > 0,
            DirtyFiles = parsed.DirtyFiles,
            ActivePass = activePass,
            LastCommitAt = lastAt,
            LastCommitSha = lastSha,
            LastCommitMessage = lastMsg,
        };
    }

    private void PopulateFullStatus(
        string repoRoot,
        string passStoreRelativePath,
        ref string? lastAt,
        ref string? lastSha,
        ref string? lastMsg,
        ref string? activePass)
    {
        var passes = PassStore.Load(repoRoot, passStoreRelativePath);
        activePass = passes.ActivePass;
        var lastCommit = GitRepositoryGuards.RunText(_runner, repoRoot, "log", "-1", "--format=%cI|%h|%s").Trim();
        if (string.IsNullOrEmpty(lastCommit) || !lastCommit.Contains('|'))
            return;

        var parts = lastCommit.Split('|', 3);
        lastAt = parts[0];
        lastSha = parts[1];
        lastMsg = parts.Length > 2 ? parts[2] : null;
    }

    public GitProcessResult Run(string repoRoot, params string[] args) => _runner.Run(repoRoot, args);

    public string RunText(string repoRoot, params string[] args) =>
        GitRepositoryGuards.RunText(_runner, repoRoot, args);

    public void EnsureGitRepo(string repoRoot) => GitRepositoryGuards.EnsureGitRepo(_runner, repoRoot);

    public string DetectDefaultBranch(string repoRoot) => GitRepositoryGuards.DetectDefaultBranch(_runner, repoRoot);
}

internal static class GitRepositoryGuards
{
    public static void EnsureGitRepo(IGitProcessRunner runner, string repoRoot)
    {
        var r = runner.Run(repoRoot, "rev-parse", "--git-dir");
        if (r.ExitCode != 0)
            throw new InvalidOperationException("Not a git repository.");
    }

    public static string RunText(IGitProcessRunner runner, string repoRoot, params string[] args)
    {
        var r = runner.Run(repoRoot, args);
        if (r.ExitCode != 0 && !string.IsNullOrWhiteSpace(r.StdErr))
            return r.StdErr;
        return r.StdOut;
    }

    public static string DetectDefaultBranch(IGitProcessRunner runner, string repoRoot)
    {
        foreach (var name in new[] { "main", "master" })
        {
            var r = runner.Run(repoRoot, "rev-parse", "--verify", name);
            if (r.ExitCode == 0)
                return name;
        }

        var sym = RunText(runner, repoRoot, "symbolic-ref", "refs/remotes/origin/HEAD").Trim();
        if (sym.StartsWith("refs/remotes/origin/", StringComparison.Ordinal))
            return sym["refs/remotes/origin/".Length..];
        return "main";
    }
}