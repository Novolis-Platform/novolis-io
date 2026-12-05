namespace Novolis.IO.Git;

internal static class GitRefLineParser
{
    public static IReadOnlyList<TipRef> ParseRefLines(string raw, GitRefKind kind)
    {
        var list = new List<TipRef>();
        foreach (var line in raw.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = line.Split('|', 2);
            if (parts.Length == 0 || string.IsNullOrWhiteSpace(parts[0]))
                continue;

            list.Add(new TipRef
            {
                Name = parts[0].Trim(),
                Kind = kind,
                Sha = parts.Length > 1 ? parts[1].Trim() : null,
            });
        }

        return list;
    }
}