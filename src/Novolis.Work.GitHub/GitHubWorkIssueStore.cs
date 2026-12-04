using Novolis.Work;
using Octokit;

namespace Novolis.Work.GitHub;

/// <summary>GitHub Issues filtered by project membership labels.</summary>
public sealed class GitHubWorkIssueStore : IWorkIssueStore
{
    readonly GitHubWorkSession _session;
    readonly GitHubWorkOptions _options;
    readonly GitHubWorkProjectStore _projects;
    readonly IIssueTemplateCatalog _templates;
    readonly GitHubWorkLabelStore _labels;

    /// <summary>Creates an issue store.</summary>
    public GitHubWorkIssueStore(
        GitHubWorkSession session,
        GitHubWorkOptions options,
        GitHubWorkProjectStore projects,
        IIssueTemplateCatalog templates,
        GitHubWorkLabelStore labels)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(projects);
        ArgumentNullException.ThrowIfNull(templates);
        ArgumentNullException.ThrowIfNull(labels);
        _session = session;
        _options = options;
        _projects = projects;
        _templates = templates;
        _labels = labels;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<WorkIssue>> ListByProjectAsync(
        WorkProjectId projectId,
        WorkIssueState? state = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        EnsureAuth();
        var project = await RequireProjectAsync(projectId, cancellationToken).ConfigureAwait(false);
        var membership = project.MembershipLabels[0];
        var request = new RepositoryIssueRequest
        {
            Filter = IssueFilter.All,
            Labels = { membership },
            State = state switch
            {
                WorkIssueState.Open => ItemStateFilter.Open,
                WorkIssueState.Closed => ItemStateFilter.Closed,
                _ => ItemStateFilter.All,
            },
        };
        var issues = await _session.Client.Issue
            .GetAllForRepository(_options.Owner, _options.Name, request)
            .ConfigureAwait(false);
        return issues
            .Where(static i => i.PullRequest is null)
            .Select(i => ToIssue(i, projectId))
            .ToArray();
    }

    /// <inheritdoc />
    public async Task<WorkIssue?> GetAsync(WorkIssueId id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        EnsureAuth();
        if (!int.TryParse(id.Value, out var number))
            return null;
        try
        {
            var issue = await _session.Client.Issue
                .Get(_options.Owner, _options.Name, number)
                .ConfigureAwait(false);
            if (issue.PullRequest is not null)
                return null;
            var projectId = await ResolveProjectIdAsync(issue, cancellationToken).ConfigureAwait(false);
            return projectId is null ? null : ToIssue(issue, projectId.Value);
        }
        catch (NotFoundException)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<WorkIssue> CreateAsync(
        CreateWorkIssueRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        EnsureAuth();
        var project = await RequireProjectAsync(request.ProjectId, cancellationToken).ConfigureAwait(false);
        var (title, body, labelNames) = await ResolveCreateFieldsAsync(request, project, cancellationToken)
            .ConfigureAwait(false);
        await EnsureLabelsAsync(labelNames, cancellationToken).ConfigureAwait(false);

        var newIssue = new NewIssue(string.IsNullOrWhiteSpace(title) ? "(untitled)" : title)
        {
            Body = body,
        };
        foreach (var label in labelNames)
            newIssue.Labels.Add(label);
        var created = await _session.Client.Issue
            .Create(_options.Owner, _options.Name, newIssue)
            .ConfigureAwait(false);
        return ToIssue(created, request.ProjectId);
    }

    async Task<(string Title, string? Body, List<string> Labels)> ResolveCreateFieldsAsync(
        CreateWorkIssueRequest request,
        WorkProject project,
        CancellationToken cancellationToken)
    {
        var title = request.Title;
        var body = request.Body;
        var labelNames = request.Labels.ToList();
        if (request.TemplateId is not null)
        {
            var template = await _templates.GetAsync(request.TemplateId, cancellationToken)
                .ConfigureAwait(false);
            if (template is not null)
            {
                if (string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(template.Title))
                    title = template.Title!;
                body ??= template.Body;
                labelNames.AddRange(template.DefaultLabels);
            }
        }

        labelNames.AddRange(project.MembershipLabels);
        return (
            title,
            body,
            labelNames.Distinct(StringComparer.OrdinalIgnoreCase).ToList());
    }

    async Task EnsureLabelsAsync(IEnumerable<string> labelNames, CancellationToken cancellationToken)
    {
        foreach (var label in labelNames)
            await _labels.EnsureAsync(label, cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<WorkIssue> SetStateAsync(
        WorkIssueId id,
        WorkIssueState state,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        EnsureAuth();
        var number = ParseNumber(id);
        var updated = await _session.Client.Issue
            .Update(_options.Owner, _options.Name, number, new IssueUpdate
            {
                State = state == WorkIssueState.Closed ? ItemState.Closed : ItemState.Open,
            })
            .ConfigureAwait(false);
        var projectId = await ResolveProjectIdAsync(updated, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Issue '{id}' is not a member of a registered project.");
        return ToIssue(updated, projectId);
    }

    /// <inheritdoc />
    public async Task<WorkIssue> SetLabelsAsync(
        WorkIssueId id,
        IReadOnlyList<string> labels,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        EnsureAuth();
        var number = ParseNumber(id);
        foreach (var label in labels)
            await _labels.EnsureAsync(label, cancellationToken: cancellationToken).ConfigureAwait(false);
        var update = new IssueUpdate();
        foreach (var label in labels.Distinct(StringComparer.OrdinalIgnoreCase))
            update.Labels.Add(label);
        var updated = await _session.Client.Issue
            .Update(_options.Owner, _options.Name, number, update)
            .ConfigureAwait(false);
        var projectId = await ResolveProjectIdAsync(updated, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Issue '{id}' is not a member of a registered project.");
        return ToIssue(updated, projectId);
    }

    /// <inheritdoc />
    public async Task<WorkComment> AddCommentAsync(
        WorkIssueId id,
        string body,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentException.ThrowIfNullOrWhiteSpace(body);
        EnsureAuth();
        var number = ParseNumber(id);
        var comment = await _session.Client.Issue.Comment
            .Create(_options.Owner, _options.Name, number, body)
            .ConfigureAwait(false);
        return new WorkComment(comment.Id.ToString(), comment.Body, comment.CreatedAt);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<WorkComment>> ListCommentsAsync(
        WorkIssueId id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        EnsureAuth();
        var number = ParseNumber(id);
        var comments = await _session.Client.Issue.Comment
            .GetAllForIssue(_options.Owner, _options.Name, number)
            .ConfigureAwait(false);
        return comments
            .Select(c => new WorkComment(c.Id.ToString(), c.Body ?? "", c.CreatedAt))
            .ToArray();
    }

    async Task<WorkProject> RequireProjectAsync(WorkProjectId id, CancellationToken cancellationToken)
    {
        var project = await _projects.GetAsync(id, cancellationToken).ConfigureAwait(false);
        return project ?? throw new InvalidOperationException($"Project '{id}' was not found.");
    }

    async Task<WorkProjectId?> ResolveProjectIdAsync(Issue issue, CancellationToken cancellationToken)
    {
        var projects = await _projects.ListAsync(cancellationToken).ConfigureAwait(false);
        var names = issue.Labels.Select(l => l.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var project in projects)
        {
            if (project.MembershipLabels.Any(names.Contains))
                return project.Id;
        }

        return null;
    }

    static WorkIssue ToIssue(Issue issue, WorkProjectId projectId) =>
        new(
            new WorkIssueId(issue.Number.ToString()),
            projectId,
            issue.Title,
            issue.Body,
            issue.State.Value == ItemState.Closed ? WorkIssueState.Closed : WorkIssueState.Open,
            issue.Labels.Select(l => l.Name).ToArray(),
            issue.UpdatedAt ?? issue.CreatedAt);

    static int ParseNumber(WorkIssueId id) =>
        int.TryParse(id.Value, out var number)
            ? number
            : throw new InvalidOperationException($"Issue id '{id}' is not a GitHub issue number.");

    void EnsureAuth()
    {
        if (!_session.IsAuthenticated)
            throw new InvalidOperationException("GitHub work session is not authenticated.");
    }
}
