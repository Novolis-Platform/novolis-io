using Novolis.Work.GitHub;
using TUnit.Core;

namespace Novolis.IO.Unit.Work;

public sealed class GitHubIssueTemplateCatalogTests
{
    [Test]
    public async Task ParseTemplate_ReadsFrontMatter()
    {
        const string text =
            """
            ---
            name: Bug report
            about: Something broke
            title: "Bug: "
            labels: ["bug", "needs-triage"]
            ---
            ## Steps

            1.
            """;

        var template = GitHubIssueTemplateCatalog.ParseTemplate("bug_report.md", text);
        await Assert.That(template).IsNotNull();
        await Assert.That(template!.Id).IsEqualTo("bug_report");
        await Assert.That(template.Name).IsEqualTo("Bug report");
        await Assert.That(template.Title).IsEqualTo("Bug: ");
        await Assert.That(template.DefaultLabels.Count).IsEqualTo(2);
        await Assert.That(template.DefaultLabels).Contains("bug");
        await Assert.That(template.DefaultLabels).Contains("needs-triage");
        await Assert.That(template.Body).Contains("## Steps");
    }

    [Test]
    public async Task ParseTemplate_WithoutFrontMatter_UsesFileBody()
    {
        var template = GitHubIssueTemplateCatalog.ParseTemplate("plain.md", "Just text");
        await Assert.That(template!.Name).IsEqualTo("plain");
        await Assert.That(template.Body).IsEqualTo("Just text");
    }
}
