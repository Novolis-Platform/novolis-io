namespace Novolis.IO.Git;

internal sealed class DiffParseState
{
    private readonly List<DiffFile> _files = [];
    private string? _path;
    private string? _oldPath;
    private bool _isBinary;
    private readonly List<DiffHunk> _fileHunks = [];
    private string? _hunkHeader;
    private readonly List<DiffLine> _lines = [];

    public void CommitHunk()
    {
        if (_hunkHeader is null)
            return;

        _fileHunks.Add(new DiffHunk { Header = _hunkHeader, Lines = _lines.ToArray() });
        _hunkHeader = null;
        _lines.Clear();
    }

    public void CommitFile()
    {
        if (_path is null)
            return;

        CommitHunk();
        _files.Add(new DiffFile
        {
            Path = _path,
            OldPath = _oldPath,
            IsBinary = _isBinary,
            Hunks = _fileHunks.ToArray(),
        });
        _path = null;
        _oldPath = null;
        _isBinary = false;
        _fileHunks.Clear();
    }

    public void HandleLine(string rawLine)
    {
        if (rawLine.StartsWith("diff --git ", StringComparison.Ordinal))
        {
            CommitFile();
            ParseDiffGitHeader(rawLine);
            return;
        }

        if (rawLine.StartsWith("Binary files ", StringComparison.Ordinal)
            || rawLine.Contains("GIT binary patch", StringComparison.Ordinal))
        {
            _isBinary = true;
            return;
        }

        if (rawLine.StartsWith("+++ ", StringComparison.Ordinal))
        {
            ApplyPlusPath(rawLine);
            return;
        }

        if (rawLine.StartsWith("--- ", StringComparison.Ordinal))
        {
            ApplyMinusPath(rawLine);
            return;
        }

        if (rawLine.StartsWith("@@", StringComparison.Ordinal))
        {
            CommitHunk();
            _hunkHeader = rawLine;
            return;
        }

        if (_hunkHeader is null)
            return;

        AppendHunkLine(rawLine);
    }

    public DiffDocument ToDocument() => new() { Files = _files };

    private void ParseDiffGitHeader(string rawLine)
    {
        var bits = rawLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (bits.Length < 4)
            return;

        _oldPath = bits[2].StartsWith("a/", StringComparison.Ordinal) ? bits[2][2..] : bits[2];
        _path = bits[3].StartsWith("b/", StringComparison.Ordinal) ? bits[3][2..] : bits[3];
    }

    private void ApplyPlusPath(string rawLine)
    {
        var p = rawLine[4..].Trim();
        if (p.StartsWith("b/", StringComparison.Ordinal))
            _path = p[2..];
        else if (p != "/dev/null")
            _path = p;
    }

    private void ApplyMinusPath(string rawLine)
    {
        var p = rawLine[4..].Trim();
        if (p.StartsWith("a/", StringComparison.Ordinal))
            _oldPath = p[2..];
        else if (p != "/dev/null")
            _oldPath = p;
    }

    private void AppendHunkLine(string rawLine)
    {
        if (rawLine.Length == 0)
        {
            _lines.Add(new DiffLine { Kind = ' ', Text = "" });
            return;
        }

        var kind = rawLine[0];
        if (kind is '+' or '-' or ' ')
            _lines.Add(new DiffLine { Kind = kind, Text = rawLine[1..] });
    }
}