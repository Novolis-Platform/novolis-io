namespace Novolis.IO.Git;

/// <summary>Parses unified git diffs into <see cref="DiffDocument"/>.</summary>
public static class DiffParser
{
    /// <summary>Parses unified diff text.</summary>
    public static DiffDocument Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return new DiffDocument();

        var state = new DiffParseState();
        foreach (var rawLine in text.Split(['\r', '\n']))
            state.HandleLine(rawLine);

        state.CommitFile();
        return state.ToDocument();
    }
}
