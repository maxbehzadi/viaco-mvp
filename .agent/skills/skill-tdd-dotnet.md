.agent/skills/skill-tdd-dotnet.md

Rule: Use xUnit + FluentAssertions + NSubstitute (and Testcontainers/In-Memory Postgres for integration).

Pattern: Write Tests/<Module>/<Feature>Tests.cs FIRST. Verify dotnet test fails. Implement Domain Entity -> Application Command/Query Handler -> Minimal API Endpoint in Viaco.Api -> EF Core Configuration. Verify dotnet test passes.

Security Check: Every repository method requires TenantId parameter; every command writes to OutboxEvents inside the same DbContext transaction.