using System.Xml.Linq;

namespace Contracts.Tests;

/// <summary>
/// M5 boundary rule: a service may reference its own layers, the shared Contracts project, and ServiceDefaults,
/// but never another service's Domain, Data, or Api project.
/// </summary>
public sealed class ServiceBoundaryTests
{
    private static readonly HashSet<string> Shared = new(StringComparer.OrdinalIgnoreCase) { "Contracts", "ServiceDefaults" };

    // Composition and demo hosts may reference several services by design.
    private static readonly HashSet<string> Composers = new(StringComparer.OrdinalIgnoreCase) { "AppHost", "Feedback.Demo" };

    private static readonly string Src = Path.Combine(FindRepoRoot(), "src");

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ClubEvents.slnx"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("ClubEvents.slnx not found above the test output folder.");
    }

    private static string ServiceOf(string projectName) => projectName.Split('.')[0];

    private static IEnumerable<(string Project, string Reference)> ProjectReferences()
    {
        foreach (var csproj in Directory.EnumerateFiles(Src, "*.csproj", SearchOption.AllDirectories)
                     .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                              && !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                              && !p.Contains($"{Path.DirectorySeparatorChar}node_modules{Path.DirectorySeparatorChar}")))
        {
            var project = Path.GetFileNameWithoutExtension(csproj);
            foreach (var reference in XDocument.Load(csproj).Descendants("ProjectReference"))
            {
                var include = reference.Attribute("Include")?.Value ?? "";
                yield return (project, Path.GetFileNameWithoutExtension(include.Replace('\\', '/')));
            }
        }
    }

    [Fact]
    public void NoServiceReferencesAnotherServicesProject()
    {
        var violations = ProjectReferences()
            .Where(r => !Composers.Contains(r.Project) && !Shared.Contains(r.Project))
            .Where(r => !Shared.Contains(r.Reference) && ServiceOf(r.Reference) != ServiceOf(r.Project))
            .Select(r => $"{r.Project} -> {r.Reference}")
            .ToList();

        Assert.True(violations.Count == 0, "Cross-service project references found:\n" + string.Join("\n", violations));
    }

    [Fact]
    public void SharedProjectsReferenceNoService()
    {
        var violations = ProjectReferences()
            .Where(r => Shared.Contains(r.Project) && !Shared.Contains(r.Reference))
            .Select(r => $"{r.Project} -> {r.Reference}")
            .ToList();

        Assert.True(violations.Count == 0, "Shared projects must not depend on a service:\n" + string.Join("\n", violations));
    }

    [Fact]
    public void ContractsHasNoPackageOrProjectDependencies()
    {
        var csproj = XDocument.Load(Path.Combine(Src, "Contracts", "Contracts.csproj"));

        Assert.Empty(csproj.Descendants("PackageReference"));
        Assert.Empty(csproj.Descendants("ProjectReference"));
    }

    [Theory]
    [InlineData("Registration.Api")]
    [InlineData("Attendance.Api")]
    [InlineData("Events.Api")]
    [InlineData("Feedback.Api")]
    public void EveryCrossServiceConsumer_ReferencesContracts(string consumer)
    {
        Assert.Contains(ProjectReferences(), r => r.Project == consumer && r.Reference == "Contracts");
    }

    [Fact]
    public void DomainProjectsStayFreeOfWebAndEfReferences()
    {
        foreach (var csproj in Directory.EnumerateFiles(Src, "*.Domain.csproj", SearchOption.AllDirectories))
        {
            var packages = XDocument.Load(csproj).Descendants("PackageReference")
                .Select(p => p.Attribute("Include")?.Value ?? "")
                .Where(p => p.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.OrdinalIgnoreCase)
                         || p.StartsWith("Microsoft.AspNetCore", StringComparison.OrdinalIgnoreCase))
                .ToList();
            Assert.True(packages.Count == 0, $"{Path.GetFileName(csproj)} references {string.Join(", ", packages)}");
        }
    }
}
