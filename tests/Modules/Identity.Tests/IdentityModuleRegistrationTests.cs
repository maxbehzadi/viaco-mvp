using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Viaco.Modules.Identity.Api;

namespace Viaco.Modules.Identity.Tests;

public sealed class IdentityModuleRegistrationTests
{
    [Fact]
    public void AddIdentityModule_RegistersCleanlyAndExposesModuleName()
    {
        var services = new ServiceCollection();

        services.AddIdentityModule();

        IdentityModule.ModuleName.Should().Be("Identity");
    }
}
