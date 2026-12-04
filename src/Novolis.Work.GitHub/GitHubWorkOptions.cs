using Novolis.Work;

namespace Novolis.Work.GitHub;

/// <summary>Repository and project registration for the GitHub work adapter.</summary>
public sealed class GitHubWorkOptions
{
    /// <summary>Creates options.</summary>
    public GitHubWorkOptions(
        string owner,
        string name,
        IReadOnlyList<GitHubWorkProjectRegistration>? projects = null,
        Func<WorkProjectId, string>? projectLabel = null,
        string? labelPrefix = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Owner = owner.Trim();
        Name = name.Trim();
        Projects = projects ?? [];
        ProjectLabel = projectLabel;
        LabelPrefix = string.IsNullOrWhiteSpace(labelPrefix) ? null : labelPrefix.Trim();
    }

    /// <summary>Repository owner.</summary>
    public string Owner { get; }

    /// <summary>Repository name.</summary>
    public string Name { get; }

    /// <summary>Host-registered projects.</summary>
    public IReadOnlyList<GitHubWorkProjectRegistration> Projects { get; }

    /// <summary>Maps project id to membership label when registration omits one. Default: id value.</summary>
    public Func<WorkProjectId, string>? ProjectLabel { get; }

    /// <summary>
    /// When set, <see cref="GitHubWorkProjectStore"/> can also discover projects from labels with this prefix.
    /// </summary>
    public string? LabelPrefix { get; }

    /// <summary>Resolves the membership label for a project id.</summary>
    public string ResolveMembershipLabel(WorkProjectId id, string? explicitLabel = null)
    {
        if (!string.IsNullOrWhiteSpace(explicitLabel))
            return explicitLabel.Trim();
        if (ProjectLabel is not null)
            return ProjectLabel(id);
        return id.Value;
    }
}
