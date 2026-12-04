using System.Text.RegularExpressions;
using Novolis.Work;
using Octokit;

namespace Novolis.Work.GitHub;

/// <summary>Reads <c>.github/ISSUE_TEMPLATE</c> from the configured repository.</summary>
public sealed class GitHubIssueTemplateCatalog : IIssueTemplateCatalog
{
    static readonly Regex FrontMatter = new(
        @"\A---\s*\r?\n(?<yaml>.*?)\r?\n---\s*\r?\n?(?<body>.*)\z",
        RegexOptions.CultureInvariant | RegexOptions.Singleline);

    readonly GitHubWorkSession _session;
    readonly GitHubWorkOptions _options;

    /// <summary>Creates a template catalog.</summary>
    public GitHubIssueTemplateCatalog(GitHubWorkSession session, GitHubWorkOptions options)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(options);
        _session = session;
        _options = options;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<IssueTemplate>> ListAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_session.IsAuthenticated)
            return [];

        try
        {
            var contents = await _session.Client.Repository.Content
                .GetAllContents(_options.Owner, _options.Name, ".github/ISSUE_TEMPLATE")
                .ConfigureAwait(false);
            var templates = new List<IssueTemplate>();
            foreach (var item in contents.Where(c =>
                         c.Type == ContentType.File
                         && (c.Name.EndsWith(".md", StringComparison.OrdinalIgnoreCase)
                             || c.Name.EndsWith(".yml", StringComparison.OrdinalIgnoreCase)
                             || c.Name.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase))))
            {
                var file = await _session.Client.Repository.Content
                    .GetAllContents(_options.Owner, _options.Name, item.Path)
                    .ConfigureAwait(false);
                var content = file.FirstOrDefault();
                if (string.IsNullOrEmpty(content?.Content))
                    continue;
                var parsed = ParseTemplate(item.Name, content.Content);
                if (parsed is not null)
                    templates.Add(parsed);
            }

            return templates.OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase).ToArray();
        }
        catch (NotFoundException)
        {
            return [];
        }
    }

    /// <inheritdoc />
    public async Task<IssueTemplate?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        var all = await ListAsync(cancellationToken).ConfigureAwait(false);
        return all.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Parses a single ISSUE_TEMPLATE markdown/YAML file.</summary>
    public static IssueTemplate? ParseTemplate(string fileName, string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var id = Path.GetFileNameWithoutExtension(fileName);
        var match = FrontMatter.Match(text);
        if (!match.Success)
            return new IssueTemplate(id, id, body: text);

        var yaml = match.Groups["yaml"].Value;
        var body = match.Groups["body"].Value;
        var name = ReadYamlScalar(yaml, "name") ?? id;
        var title = ReadYamlScalar(yaml, "title");
        var about = ReadYamlScalar(yaml, "about");
        var labels = ReadYamlList(yaml, "labels");
        return new IssueTemplate(id, name, title, string.IsNullOrWhiteSpace(body) ? about : body, labels);
    }

    static string? ReadYamlScalar(string yaml, string key)
    {
        foreach (var rawLine in yaml.Split('\n'))
        {
            var line = rawLine.TrimEnd('\r');
            if (!line.StartsWith(key + ":", StringComparison.OrdinalIgnoreCase))
                continue;
            var value = line[(key.Length + 1)..].Trim().Trim('"', '\'');
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }

        return null;
    }

    static IReadOnlyList<string> ReadYamlList(string yaml, string key)
    {
        var lines = yaml.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].TrimEnd('\r');
            if (!line.StartsWith(key + ":", StringComparison.OrdinalIgnoreCase))
                continue;
            var inline = line[(key.Length + 1)..].Trim();
            if (inline.StartsWith('[') && inline.EndsWith(']'))
            {
                return inline.Trim('[', ']')
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(s => s.Trim('"', '\''))
                    .Where(s => s.Length > 0)
                    .ToArray();
            }

            var values = new List<string>();
            for (var j = i + 1; j < lines.Length; j++)
            {
                var item = lines[j].TrimEnd('\r').Trim();
                if (!item.StartsWith("- ", StringComparison.Ordinal))
                    break;
                values.Add(item[2..].Trim().Trim('"', '\''));
            }

            return values;
        }

        return [];
    }
}
