using System.Globalization;

namespace Novolis.IO.Git;

internal sealed class GitRepositoryPassWorkflow
{
    private readonly GitRepositoryCommands _commands;
    private readonly string _passStoreRelativePath;

    public GitRepositoryPassWorkflow(GitRepositoryCommands commands, string passStoreRelativePath)
    {
        _commands = commands;
        _passStoreRelativePath = passStoreRelativePath;
    }

    public GitOperationResult Checkpoint(string repoRoot, string message, CheckpointOptions? options = null)
    {
        _commands.EnsureGitRepo(repoRoot);
        if (string.IsNullOrWhiteSpace(message))
            return GitOperationResult.Fail("checkpoint", "Message is required.");

        options ??= new CheckpointOptions();
        var add = StageCheckpoint(repoRoot, options);
        if (add.ExitCode != 0)
            return GitOperationResult.Fail("checkpoint", add.StdErr.Trim(), add);

        var commit = _commands.Run(repoRoot, "commit", "-m", message, "--no-verify");
        if (commit.ExitCode != 0)
            return FailCheckpointCommit(commit);

        return CompleteCheckpoint(repoRoot, message, options);
    }

    private GitProcessResult StageCheckpoint(string repoRoot, CheckpointOptions options)
    {
        if (options.Pathspecs is { Count: > 0 })
        {
            var args = new List<string> { "add", "--" };
            args.AddRange(options.Pathspecs);
            return _commands.Run(repoRoot, args.ToArray());
        }

        return _commands.Run(repoRoot, "add", "-A");
    }

    private static GitOperationResult FailCheckpointCommit(GitProcessResult commit)
    {
        if (commit.StdOut.Contains("nothing to commit", StringComparison.OrdinalIgnoreCase)
            || commit.StdErr.Contains("nothing to commit", StringComparison.OrdinalIgnoreCase))
            return GitOperationResult.Fail("checkpoint", "Nothing to commit.", commit);

        return GitOperationResult.Fail("checkpoint", commit.StdErr.Trim(), commit);
    }

    private GitOperationResult CompleteCheckpoint(string repoRoot, string message, CheckpointOptions options)
    {
        var sha = _commands.RunText(repoRoot, "rev-parse", "HEAD").Trim();
        if (!options.Push)
            return GitOperationResult.Success("checkpoint", "Checkpoint committed.", new { sha, message });

        var push = _commands.Run(repoRoot, "push");
        if (push.ExitCode != 0)
            return GitOperationResult.Fail("checkpoint", $"Committed {sha} but push failed: {push.StdErr.Trim()}", new { sha, push });

        return GitOperationResult.Success("checkpoint", "Checkpoint committed.", new { sha, message });
    }

    public GitOperationResult PassStart(string repoRoot)
    {
        _commands.EnsureGitRepo(repoRoot);
        var passes = PassStore.Load(repoRoot, _passStoreRelativePath);
        if (!string.IsNullOrEmpty(passes.ActivePass))
            return GitOperationResult.Fail("pass start", $"Pass already active: {passes.ActivePass}.");

        var id = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
        var branch = $"pass/{id}";
        var create = _commands.Run(repoRoot, "checkout", "-b", branch);
        if (create.ExitCode != 0)
            return GitOperationResult.Fail("pass start", create.StdErr.Trim(), create);

        var push = _commands.Run(repoRoot, "push", "-u", "origin", branch);
        if (push.ExitCode != 0)
            return GitOperationResult.Fail("pass start", push.StdErr.Trim(), push);

        RecordPassStart(repoRoot, passes, id, branch);
        return GitOperationResult.Success("pass start", $"Started pass {id}.", new { id, branch });
    }

    private void RecordPassStart(string repoRoot, PassesFile passes, string id, string branch)
    {
        passes.Passes.Add(new PassEntry(id, branch, DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture), null));
        passes.ActivePass = id;
        PassStore.Save(repoRoot, _passStoreRelativePath, passes);
    }

    public GitOperationResult PassFinish(string repoRoot)
    {
        _commands.EnsureGitRepo(repoRoot);
        var passes = PassStore.Load(repoRoot, _passStoreRelativePath);
        if (string.IsNullOrEmpty(passes.ActivePass))
            return GitOperationResult.Fail("pass finish", "No active pass.");

        var active = ResolveActivePass(passes);
        var defaultBranch = _commands.DetectDefaultBranch(repoRoot);
        var mergeError = TryMergeActivePass(repoRoot, active, defaultBranch);
        if (mergeError is not null)
            return mergeError;

        return PushPassFinish(repoRoot, passes, active, defaultBranch);
    }

    private static PassEntry ResolveActivePass(PassesFile passes) =>
        passes.Passes.FirstOrDefault(p => p.Id == passes.ActivePass)
        ?? throw new InvalidOperationException($"Active pass not found: {passes.ActivePass}");

    private GitOperationResult? TryMergeActivePass(string repoRoot, PassEntry active, string defaultBranch)
    {
        var checkout = _commands.Run(repoRoot, "checkout", defaultBranch);
        if (checkout.ExitCode != 0)
            return GitOperationResult.Fail("pass finish", checkout.StdErr.Trim(), checkout);

        var merge = _commands.Run(repoRoot, "merge", active.Branch, "-m", $"Merge pass {active.Id}");
        if (merge.ExitCode != 0)
            return GitOperationResult.Fail("pass finish", merge.StdErr.Trim(), merge);

        return null;
    }

    private GitOperationResult PushPassFinish(string repoRoot, PassesFile passes, PassEntry active, string defaultBranch)
    {
        var push = _commands.Run(repoRoot, "push", "origin", defaultBranch);
        if (push.ExitCode != 0)
            return GitOperationResult.Fail("pass finish", push.StdErr.Trim(), push);

        FinalizePassRecord(repoRoot, passes, active);
        return GitOperationResult.Success("pass finish", $"Merged pass {active.Id} into {defaultBranch}.",
            new { passId = active.Id, branch = active.Branch, mergedInto = defaultBranch });
    }

    private void FinalizePassRecord(string repoRoot, PassesFile passes, PassEntry active)
    {
        active.FinishedAt = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
        ClearActivePass(repoRoot, passes);
    }

    private void ClearActivePass(string repoRoot, PassesFile passes)
    {
        passes.ActivePass = null;
        PassStore.Save(repoRoot, _passStoreRelativePath, passes);
    }

    public GitOperationResult CreateRevisionTag(string repoRoot, string tag)
    {
        _commands.EnsureGitRepo(repoRoot);
        if (string.IsNullOrWhiteSpace(tag))
            return GitOperationResult.Fail("revision create", "Tag is required.");

        var defaultBranch = _commands.DetectDefaultBranch(repoRoot);
        var checkout = _commands.Run(repoRoot, "checkout", defaultBranch);
        if (checkout.ExitCode != 0)
            return GitOperationResult.Fail("revision create", checkout.StdErr.Trim(), checkout);

        var tagResult = _commands.Run(repoRoot, "tag", tag, defaultBranch);
        if (tagResult.ExitCode != 0)
            return GitOperationResult.Fail("revision create", tagResult.StdErr.Trim(), tagResult);

        var push = _commands.Run(repoRoot, "push", "origin", tag);
        if (push.ExitCode != 0)
            return GitOperationResult.Fail("revision create", push.StdErr.Trim(), push);

        return GitOperationResult.Success("revision create", $"Tagged {tag} on {defaultBranch}.", new { tag, branch = defaultBranch });
    }
}