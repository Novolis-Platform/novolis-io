namespace Novolis.IO.Git;

internal static class GitStashListParser
{
    public static IReadOnlyList<StashEntry> Parse(string raw)
    {
        var list = new List<StashEntry>();
        foreach (var line in raw.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var entry = TryParseLine(line);
            if (entry is not null)
                list.Add(entry);
        }

        return list;
    }

    private static StashEntry? TryParseLine(string line)
    {
        var parts = line.Split('\u001f');
        if (parts.Length < 2)
            return null;

        var gd = parts[0].Trim();
        return new StashEntry
        {
            Index = ParseStashIndex(gd),
            Message = parts[1].Trim(),
            At = parts.Length > 2 ? parts[2].Trim() : null,
            Sha = parts.Length > 3 ? parts[3].Trim() : null,
        };
    }

    private static int ParseStashIndex(string gd)
    {
        var open = gd.IndexOf('{');
        var close = gd.IndexOf('}');
        if (open < 0 || close <= open)
            return 0;

        return int.TryParse(gd[(open + 1)..close], out var idx) ? idx : 0;
    }
}