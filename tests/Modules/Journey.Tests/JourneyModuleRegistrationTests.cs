using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Viaco.Modules.Journey.Api;

namespace Viaco.Modules.Journey.Tests;

public sealed class JourneyModuleRegistrationTests
{
    [Fact]
    public void AddJourneyModule_RegistersCleanlyAndExposesModuleName()
    {
        var services = new ServiceCollection();

        services.AddJourneyModule();

        JourneyModule.ModuleName.Should().Be("Journey");
    }
}
