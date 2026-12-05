namespace Novolis.IO.Git;

internal readonly struct GitCommitDiffSummary
{
    public int Added { get; init; }
    public int Deleted { get; init; }
    public int Modified { get; init; }
    public List<string> Paths { get; init; }

    public static GitCommitDiffSummary Parse(string nameStatus)
    {
        var paths = new List<string>();
        var added = 0;
        var deleted = 0;
        var modified = 0;
        foreach (var line in nameStatus.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var tab = line.IndexOf('\t');
            if (tab <= 0)
                continue;

            var status = line[..tab];
            paths.Add(line[(tab + 1)..]);
            if (status.StartsWith('A'))
                added++;
            else if (status.StartsWith('D'))
                deleted++;
            else
                modified++;
        }

        return new GitCommitDiffSummary
        {
            Added = added,
            Deleted = deleted,
            Modified = modified,
            Paths = paths,
        };
    }
}