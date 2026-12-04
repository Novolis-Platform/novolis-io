namespace Novolis.Work.GitHub;

/// <summary>Host-supplied project row for a GitHub repository.</summary>
public sealed class GitHubWorkProjectRegistration
{
    /// <summary>Creates a registration.</summary>
    public GitHubWorkProjectRegistration(
        string id,
        string title,
        string? description = null,
        string? membershipLabel = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        Id = id.Trim();
        Title = title.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        MembershipLabel = string.IsNullOrWhiteSpace(membershipLabel) ? null : membershipLabel.Trim();
    }

    /// <summary>Work project id.</summary>
    public string Id { get; }

    /// <summary>Display title.</summary>
    public string Title { get; }

    /// <summary>Optional description.</summary>
    public string? Description { get; }

    /// <summary>Membership label; when null, <see cref="GitHubWorkOptions.ResolveMembershipLabel"/> applies.</summary>
    public string? MembershipLabel { get; }
}
