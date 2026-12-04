using Novolis.Work;

namespace Novolis.Work.GitHub;

/// <summary>Projects from host registrations and optional label-prefix discovery.</summary>
public sealed class GitHubWorkProjectStore : IWorkProjectStore
{
    readonly GitHubWorkSession _session;
    readonly GitHubWorkOptions _options;
    readonly GitHubWorkLabelStore _labels;
    readonly Dictionary<string, WorkProject> _extra = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Creates a project store.</summary>
    public GitHubWorkProjectStore(
        GitHubWorkSession session,
        GitHubWorkOptions options,
        GitHubWorkLabelStore labels)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(labels);
        _session = session;
        _options = options;
        _labels = labels;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<WorkProject>> ListAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var map = new Dictionary<string, WorkProject>(StringComparer.OrdinalIgnoreCase);
        foreach (var registration in _options.Projects)
        {
            var project = FromRegistration(registration);
            map[project.Id.Value] = project;
        }

        foreach (var pair in _extra)
            map[pair.Key] = pair.Value;

        if (_options.LabelPrefix is not null)
        {
            var labels = await _labels.ListAsync(cancellationToken).ConfigureAwait(false);
            foreach (var label in labels)
            {
                if (!label.Name.StartsWith(_options.LabelPrefix, StringComparison.OrdinalIgnoreCase))
                    continue;
                var idValue = label.Name[_options.LabelPrefix.Length..];
                if (string.IsNullOrWhiteSpace(idValue) || map.ContainsKey(idValue))
                    continue;
                var id = new WorkProjectId(idValue);
                map[idValue] = new WorkProject(id, idValue, label.Description, [label.Name]);
            }
        }

        return map.Values.OrderBy(p => p.Title, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    /// <inheritdoc />
    public async Task<WorkProject?> GetAsync(WorkProjectId id, CancellationToken cancellationToken = default)
    {
        var all = await ListAsync(cancellationToken).ConfigureAwait(false);
        return all.FirstOrDefault(p => p.Id == id);
    }

    /// <inheritdoc />
    public async Task<WorkProject> CreateAsync(
        string title,
        string? description = null,
        IReadOnlyList<string>? membershipLabels = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_session.IsAuthenticated)
            throw new InvalidOperationException("GitHub work session is not authenticated.");

        var id = new WorkProjectId(Slugify(title));
        var labelName = membershipLabels is { Count: > 0 }
            ? membershipLabels[0]
            : _options.ResolveMembershipLabel(id);
        await _labels.EnsureAsync(labelName, description: description, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        var project = new WorkProject(id, title, description, [labelName]);
        _extra[id.Value] = project;
        return project;
    }

    WorkProject FromRegistration(GitHubWorkProjectRegistration registration)
    {
        var id = new WorkProjectId(registration.Id);
        var label = _options.ResolveMembershipLabel(id, registration.MembershipLabel);
        return new WorkProject(id, registration.Title, registration.Description, [label]);
    }

    static string Slugify(string title)
    {
        var chars = title.ToLowerInvariant()
            .Select(c => char.IsLetterOrDigit(c) ? c : '-')
            .ToArray();
        var slug = new string(chars);
        while (slug.Contains("--", StringComparison.Ordinal))
            slug = slug.Replace("--", "-", StringComparison.Ordinal);
        slug = slug.Trim('-');
        return string.IsNullOrWhiteSpace(slug) ? Guid.NewGuid().ToString("N")[..8] : slug;
    }
}
