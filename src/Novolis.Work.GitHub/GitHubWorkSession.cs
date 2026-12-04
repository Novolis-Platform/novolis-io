using Novolis.IO.GitHub;
using Novolis.Work;
using Octokit;

namespace Novolis.Work.GitHub;

/// <summary>Authenticated GitHub session for work stores. Token stays inside the adapter.</summary>
public sealed class GitHubWorkSession : IWorkSession
{
    GitHubWorkSession(GitHubClient client, string? displayName, bool authenticated)
    {
        Client = client;
        DisplayName = displayName;
        IsAuthenticated = authenticated;
    }

    internal GitHubClient Client { get; }

    /// <inheritdoc />
    public bool IsAuthenticated { get; }

    /// <inheritdoc />
    public string? DisplayName { get; }

    /// <summary>Creates a session from an access token after validating it.</summary>
    public static async Task<GitHubWorkSession> CreateAsync(
        string accessToken,
        string productHeader = "Novolis.Work.GitHub",
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);
        cancellationToken.ThrowIfCancellationRequested();
        if (!await GitHubAccessToken.TryValidateAsync(accessToken, productHeader, cancellationToken)
                .ConfigureAwait(false))
        {
            throw new InvalidOperationException("GitHub access token is missing, expired, or rejected.");
        }

        var client = SparseRepoMirror.CreateClient(accessToken, productHeader);
        var user = await client.User.Current().ConfigureAwait(false);
        return new GitHubWorkSession(client, user.Login, authenticated: true);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
