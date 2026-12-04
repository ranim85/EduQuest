using System.Reflection;
using System.Xml.Linq;
using EduQuest.Application.Abstractions;
using EduQuest.Contracts;
using EduQuest.Domain.Common;

namespace EduQuest.ArchitectureTests;

/// <summary>
/// The dependency rule of Clean Architecture, checked twice: on the compiled assemblies (what really ships)
/// and on the .csproj graph (what a developer could add tomorrow).
/// </summary>
public sealed class LayerDependencyTests
{
    private static readonly Assembly Domain = typeof(DomainException).Assembly;
    private static readonly Assembly Contracts = typeof(AuthResponse).Assembly;
    private static readonly Assembly Application = typeof(IUnitOfWork).Assembly;

    private static IReadOnlyList<string> References(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(a => a.Name ?? string.Empty).ToList();

    private static bool IsFramework(string name) =>
        name is "netstandard" or "mscorlib" || name.StartsWith("System", StringComparison.Ordinal) || name.StartsWith("Microsoft.Win32", StringComparison.Ordinal);

    [Fact]
    public void Domain_depends_on_nothing_but_the_base_class_library()
    {
        var offenders = References(Domain).Where(n => !IsFramework(n)).ToList();
        Assert.True(offenders.Count == 0, $"Domain must stay pure, but references: {string.Join(", ", offenders)}");
    }

    [Fact]
    public void Contracts_depend_on_nothing_but_the_base_class_library()
    {
        var offenders = References(Contracts).Where(n => !IsFramework(n)).ToList();
        Assert.True(offenders.Count == 0, $"Contracts are shared with the browser, but reference: {string.Join(", ", offenders)}");
    }

    [Fact]
    public void Application_only_knows_domain_and_contracts()
    {
        var allowed = new[] { "EduQuest.Domain", "EduQuest.Contracts" };
        var offenders = References(Application).Where(n => !IsFramework(n) && !allowed.Contains(n)).ToList();
        Assert.True(offenders.Count == 0, $"Application must not depend on frameworks/infrastructure: {string.Join(", ", offenders)}");
    }

    [Theory]
    [InlineData("Microsoft.EntityFrameworkCore")]
    [InlineData("Microsoft.AspNetCore")]
    [InlineData("EduQuest.Infrastructure")]
    [InlineData("EduQuest.Api")]
    public void Inner_layers_never_reference_outer_technology(string forbidden)
    {
        foreach (var assembly in new[] { Domain, Contracts, Application })
            Assert.DoesNotContain(References(assembly), n => n.StartsWith(forbidden, StringComparison.Ordinal));
    }

    /// <summary>Allowed project references: anything else is an architecture violation.</summary>
    public static readonly Dictionary<string, string[]> AllowedProjectReferences = new()
    {
        ["EduQuest.Domain"] = [],
        ["EduQuest.Contracts"] = [],
        ["EduQuest.Application"] = ["EduQuest.Domain", "EduQuest.Contracts"],
        ["EduQuest.Infrastructure"] = ["EduQuest.Application"],
        ["EduQuest.Web"] = ["EduQuest.Contracts"],                         // the browser never sees the domain
        ["EduQuest.Api"] = ["EduQuest.Infrastructure", "EduQuest.Web"]     // composition root
    };

    [Fact]
    public void Project_graph_follows_the_dependency_rule()
    {
        var src = Path.Combine(RepositoryRoot(), "src");
        var projects = Directory.GetFiles(src, "*.csproj", SearchOption.AllDirectories);
        Assert.NotEmpty(projects);

        foreach (var csproj in projects)
        {
            var name = Path.GetFileNameWithoutExtension(csproj);
            Assert.True(AllowedProjectReferences.ContainsKey(name), $"New project '{name}': declare its allowed references.");
            var references = XDocument.Load(csproj).Descendants("ProjectReference")
                .Select(e => Path.GetFileNameWithoutExtension(e.Attribute("Include")!.Value.Replace('\\', '/')))
                .ToList();
            var illegal = references.Except(AllowedProjectReferences[name]).ToList();
            Assert.True(illegal.Count == 0, $"{name} must not reference {string.Join(", ", illegal)}");
        }
    }

    [Fact]
    public void Package_versions_are_centrally_managed()
    {
        var root = RepositoryRoot();
        foreach (var csproj in Directory.GetFiles(root, "*.csproj", SearchOption.AllDirectories).Where(p => !p.Contains("/bin/") && !p.Contains("/obj/")))
        {
            var versioned = XDocument.Load(csproj).Descendants("PackageReference").Where(e => e.Attribute("Version") is not null).ToList();
            Assert.True(versioned.Count == 0, $"{Path.GetFileName(csproj)} pins a version: use Directory.Packages.props");
        }
    }

    internal static string RepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "EduQuest.sln"))) dir = dir.Parent;
        return dir?.FullName
            ?? Environment.GetEnvironmentVariable("EDUQUEST_ROOT")
            ?? throw new InvalidOperationException("EduQuest.sln not found above the test binaries (set EDUQUEST_ROOT).");
    }
}
