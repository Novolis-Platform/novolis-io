namespace Novolis.IO.Git;

internal static class GitPorcelainStatusParser
{
    public static void ParseBranchHeader(string header, out string branch, out string? upstream, out int ahead, out int behind)
    {
        branch = "HEAD";
        upstream = null;
        ahead = 0;
        behind = 0;
        ParseBranchCore(header, ref branch, ref upstream);
        ParseBranchTrackingMeta(header, ref ahead, ref behind);
    }

    private static void ParseBranchCore(string header, ref string branch, ref string? upstream)
    {
        var bracket = header.IndexOf(" [", StringComparison.Ordinal);
        var core = bracket >= 0 ? header[..bracket] : header;
        var dots = core.IndexOf("...", StringComparison.Ordinal);
        if (dots >= 0)
        {
            branch = core[..dots].Trim();
            upstream = core[(dots + 3)..].Trim();
            return;
        }

        branch = core.Trim();
    }

    private static void ParseBranchTrackingMeta(string header, ref int ahead, ref int behind)
    {
        var bracket = header.IndexOf(" [", StringComparison.Ordinal);
        if (bracket < 0)
            return;

        var meta = header[(bracket + 2)..].Trim().TrimEnd(']');
        foreach (var part in meta.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            ApplyAheadBehindToken(part, ref ahead, ref behind);
    }

    public static (int ahead, int behind) ParseAheadBehind(string line)
    {
        var parts = line.Split('\t', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length >= 2
            && int.TryParse(parts[0], out var behind)
            && int.TryParse(parts[1], out var ahead))
            return (ahead, behind);
        return (0, 0);
    }

    private static void ApplyAheadBehindToken(string part, ref int ahead, ref int behind)
    {
        if (part.StartsWith("ahead ", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(part["ahead ".Length..], out var a))
            ahead = a;
        else if (part.StartsWith("behind ", StringComparison.OrdinalIgnoreCase)
                 && int.TryParse(part["behind ".Length..], out var b))
            behind = b;
    }

    public static (string Branch, string? Upstream, int Ahead, int Behind, List<string> DirtyFiles) ParsePorcelain(
        string statusOut)
    {
        var lines = statusOut.Split(['\r', '\n'], StringSplitOptions.None);
        var branch = "HEAD";
        string? upstream = null;
        var ahead = 0;
        var behind = 0;
        var dirtyFiles = new List<string>();

        foreach (var line in lines)
        {
            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                ParseBranchHeader(line[3..], out branch, out upstream, out ahead, out behind);
                continue;
            }

            if (line.Length > 0)
                dirtyFiles.Add(line);
        }

        return (branch, upstream, ahead, behind, dirtyFiles);
    }
}