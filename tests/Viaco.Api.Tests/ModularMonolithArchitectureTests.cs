using System.Xml.Linq;
using FluentAssertions;

namespace Viaco.Api.Tests;

public sealed class ModularMonolithArchitectureTests
{
    private static readonly string[] Modules = ["Identity", "Knowledge", "Journey", "Management"];
    private static readonly string[] Layers = ["Domain", "Application", "Infrastructure", "Api"];

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Viaco.slnx")))
        {
            dir = dir.Parent;
        }

        dir.Should().NotBeNull("repository root containing Viaco.slnx must exist");
        return dir!.FullName;
    }

    [Fact]
    public void Solution_ContainsApiSharedAllFourModulesAndTestProjects()
    {
        var root = FindRepoRoot();
        var slnx = File.ReadAllText(Path.Combine(root, "Viaco.slnx"));

        slnx.Should().Contain("src/Viaco.Api/Viaco.Api.csproj");
        slnx.Should().Contain("src/Viaco.Shared/Viaco.Shared.csproj");
        slnx.Should().Contain("tests/Viaco.Api.Tests/Viaco.Api.Tests.csproj");

        foreach (var module in Modules)
        {
            foreach (var layer in Layers)
            {
                slnx.Should().Contain($"src/Modules/{module}/{layer}/Viaco.Modules.{module}.{layer}.csproj");
            }

            slnx.Should().Contain($"tests/Modules/{module}.Tests/Viaco.Modules.{module}.Tests.csproj");
        }
    }

    [Fact]
    public void ModuleProjects_RespectStrictLayerAndModuleBoundaries()
    {
        var root = FindRepoRoot();

        foreach (var module in Modules)
        {
            var otherModules = Modules.Where(m => m != module).ToArray();

            foreach (var layer in Layers)
            {
                var csprojPath = Path.Combine(root, "src", "Modules", module, layer, $"Viaco.Modules.{module}.{layer}.csproj");
                var doc = XDocument.Load(csprojPath);
                var references = doc.Descendants("ProjectReference")
                    .Select(e => e.Attribute("Include")?.Value ?? string.Empty)
                    .ToArray();

                foreach (var other in otherModules)
                {
                    references.Should().NotContain(
                        r => r.Contains($"Viaco.Modules.{other}.", StringComparison.OrdinalIgnoreCase),
                        $"module {module}.{layer} must not cross-reference module {other}");
                }

                if (layer == "Domain")
                {
                    references.Should().NotContain(r => r.Contains(".Application.") || r.Contains(".Infrastructure.") || r.Contains(".Api."));
                }
                else if (layer == "Application")
                {
                    references.Should().NotContain(r => r.Contains(".Infrastructure.") || r.Contains(".Api."));
                }
                else if (layer == "Infrastructure")
                {
                    references.Should().NotContain(r => r.Contains(".Api."));
                }
            }
        }
    }

    [Fact]
    public void SharedProject_HasNoProjectReferencesToModulesOrHost()
    {
        var root = FindRepoRoot();
        var sharedCsproj = Path.Combine(root, "src", "Viaco.Shared", "Viaco.Shared.csproj");
        var doc = XDocument.Load(sharedCsproj);
        var references = doc.Descendants("ProjectReference").ToArray();

        references.Should().BeEmpty("Viaco.Shared must stay dependency-free of modules and Viaco.Api");
    }
}
