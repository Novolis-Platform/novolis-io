using Novolis.Work;
using Octokit;

namespace Novolis.Work.GitHub;

/// <summary>Repository labels via Octokit.</summary>
public sealed class GitHubWorkLabelStore : IWorkLabelStore
{
    readonly GitHubWorkSession _session;
    readonly GitHubWorkOptions _options;

    /// <summary>Creates a label store.</summary>
    public GitHubWorkLabelStore(GitHubWorkSession session, GitHubWorkOptions options)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(options);
        _session = session;
        _options = options;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<WorkLabel>> ListAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        EnsureAuth();
        var labels = await _session.Client.Issue.Labels
            .GetAllForRepository(_options.Owner, _options.Name)
            .ConfigureAwait(false);
        return labels
            .Select(static l => new WorkLabel(l.Name, l.Color, l.Description))
            .OrderBy(l => l.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    /// <inheritdoc />
    public async Task<WorkLabel> EnsureAsync(
        string name,
        string? color = null,
        string? description = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        EnsureAuth();
        var existing = await _session.Client.Issue.Labels
            .GetAllForRepository(_options.Owner, _options.Name)
            .ConfigureAwait(false);
        var match = existing.FirstOrDefault(l =>
            string.Equals(l.Name, name, StringComparison.OrdinalIgnoreCase));
        if (match is not null)
            return new WorkLabel(match.Name, match.Color, match.Description);

        var created = await _session.Client.Issue.Labels
            .Create(_options.Owner, _options.Name, new NewLabel(name.Trim(), color ?? "ededed")
            {
                Description = description,
            })
            .ConfigureAwait(false);
        return new WorkLabel(created.Name, created.Color, created.Description);
    }

    void EnsureAuth()
    {
        if (!_session.IsAuthenticated)
            throw new InvalidOperationException("GitHub work session is not authenticated.");
    }
}
