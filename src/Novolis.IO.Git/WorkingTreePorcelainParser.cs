namespace Novolis.IO.Git;

internal static class WorkingTreePorcelainParser
{
    public static WorkingTreeStatus Parse(string porcelain)
    {
        var staged = new List<WorkingTreeEntry>();
        var unstaged = new List<WorkingTreeEntry>();
        var untracked = new List<WorkingTreeEntry>();

        foreach (var line in porcelain.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
            ClassifyLine(line, staged, unstaged, untracked);

        return new WorkingTreeStatus { Staged = staged, Unstaged = unstaged, Untracked = untracked };
    }

    private static void ClassifyLine(
        string line,
        List<WorkingTreeEntry> staged,
        List<WorkingTreeEntry> unstaged,
        List<WorkingTreeEntry> untracked)
    {
        if (line.Length < 3)
            return;

        var code = line[..2];
        var path = NormalizePath(line[3..].Trim());
        if (code is "??" or "!!")
        {
            untracked.Add(new WorkingTreeEntry { Path = path, Group = WorkingTreeGroup.Untracked, StatusCode = code });
            return;
        }

        if (code[0] is not ' ' and not '?')
            staged.Add(new WorkingTreeEntry { Path = path, Group = WorkingTreeGroup.Staged, StatusCode = code });
        if (code[1] is not ' ' and not '?')
            unstaged.Add(new WorkingTreeEntry { Path = path, Group = WorkingTreeGroup.Unstaged, StatusCode = code });
    }

    private static string NormalizePath(string path)
    {
        if (!path.Contains(" -> ", StringComparison.Ordinal))
            return path;

        return path[(path.IndexOf(" -> ", StringComparison.Ordinal) + 4)..];
    }
}