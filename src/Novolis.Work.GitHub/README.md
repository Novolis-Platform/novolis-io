# Novolis.Work.GitHub

GitHub Issues adapter for [`Novolis.Work.Abstractions`](https://github.com/Novolis-Platform/novolis-workspaces): label-membership projects, labels, comments, and `.github/ISSUE_TEMPLATE` catalog.

Requires a personal access token or device-flow OAuth token with **`repo`** scope for private repositories (same token used by `Novolis.IO.GitHub` sparse mirrors).

## Install

```xml
<PackageReference Include="Novolis.Work.GitHub" Version="2027.0.*" />
```

GitHub Packages: `https://nuget.pkg.github.com/Novolis-Platform/index.json`

## Quick start

```csharp
var session = await GitHubWorkSession.CreateAsync(accessToken);
var options = new GitHubWorkOptions(
    owner: "frankhaugen",
    name: "books",
    projects:
    [
        new GitHubWorkProjectRegistration("my-novel", "My Novel", membershipLabel: "novel:my-novel"),
    ],
    projectLabel: id => $"novel:{id.Value}");

var labels = new GitHubWorkLabelStore(session, options);
var projects = new GitHubWorkProjectStore(session, options, labels);
var templates = new GitHubIssueTemplateCatalog(session, options);
var issues = new GitHubWorkIssueStore(session, options, projects, templates, labels);
```

Host apps supply project → membership label mapping. This package does not encode novel schemes or manuscript paths.
