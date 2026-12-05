namespace Novolis.IO.Git;

internal static class GitCommitLogParser
{
    public static IReadOnlyList<CommitInfo> ParseRecords(string raw)
    {
        var list = new List<CommitInfo>();
        foreach (var record in raw.Split('\u001e', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var info = TryParseRecord(record);
            if (info is not null)
                list.Add(info);
        }

        return list;
    }

    public static CommitInfo ParseSingleCommit(string show, string sha)
    {
        var info = TryParseRecord(show.TrimEnd('\u001e'));
        if (info is null)
            throw new InvalidOperationException($"Commit not found: {sha}");
        return info;
    }

    private static CommitInfo? TryParseRecord(string record)
    {
        var parts = record.Split('\u001f');
        if (parts.Length < 8)
            return null;

        var parents = string.IsNullOrWhiteSpace(parts[7])
            ? Array.Empty<string>()
            : parts[7].Split(' ', StringSplitOptions.RemoveEmptyEntries);

        return new CommitInfo
        {
            Sha = parts[0].Trim(),
            ShortSha = parts[1].Trim(),
            Subject = parts[2].Trim(),
            Body = string.IsNullOrWhiteSpace(parts[3]) ? null : parts[3].Trim(),
            AuthorName = parts[4].Trim(),
            AuthorEmail = parts[5].Trim(),
            AuthorAt = parts[6].Trim(),
            Parents = parents,
        };
    }
}