namespace Viaco.Api.Health;

public sealed class DependencyHealthOptions
{
    public const string SectionName = "HealthChecks";

    public bool UseStubChecks { get; set; }

    public int TimeoutSeconds { get; set; } = 3;
}
