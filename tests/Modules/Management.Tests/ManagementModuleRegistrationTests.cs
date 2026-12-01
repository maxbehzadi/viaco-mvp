using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Viaco.Modules.Management.Api;

namespace Viaco.Modules.Management.Tests;

public sealed class ManagementModuleRegistrationTests
{
    [Fact]
    public void AddManagementModule_RegistersCleanlyAndExposesModuleName()
    {
        var services = new ServiceCollection();

        services.AddManagementModule();

        ManagementModule.ModuleName.Should().Be("Management");
    }
}
