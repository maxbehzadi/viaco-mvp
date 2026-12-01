using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Viaco.Modules.Knowledge.Api;

namespace Viaco.Modules.Knowledge.Tests;

public sealed class KnowledgeModuleRegistrationTests
{
    [Fact]
    public void AddKnowledgeModule_RegistersCleanlyAndExposesModuleName()
    {
        var services = new ServiceCollection();

        services.AddKnowledgeModule();

        KnowledgeModule.ModuleName.Should().Be("Knowledge");
    }
}
