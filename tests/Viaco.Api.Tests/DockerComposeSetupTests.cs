using FluentAssertions;

namespace Viaco.Api.Tests;

public sealed class DockerComposeSetupTests
{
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
    public void DockerCompose_ExistsAndDefinesPostgres16QdrantAndMinioWithHealthChecks()
    {
        var root = FindRepoRoot();
        var composePath = Path.Combine(root, "docker-compose.yml");

        File.Exists(composePath).Should().BeTrue("docker-compose.yml must exist at repository root");

        var yaml = File.ReadAllText(composePath);

        yaml.Should().Contain("postgres:");
        yaml.Should().Contain("postgres:16");
        yaml.Should().Contain("pg_isready");

        yaml.Should().Contain("qdrant:");
        yaml.Should().Contain("qdrant/qdrant");

        yaml.Should().Contain("minio:");
        yaml.Should().Contain("minio/minio");

        var healthCheckCount = yaml.Split("healthcheck:", StringSplitOptions.None).Length - 1;
        healthCheckCount.Should().BeGreaterThanOrEqualTo(3, "postgres, qdrant, and minio must each define a healthcheck");
    }

    [Fact]
    public void EnvExample_ExistsAtRepoRoot()
    {
        var root = FindRepoRoot();
        var envExamplePath = Path.Combine(root, ".env.example");

        File.Exists(envExamplePath).Should().BeTrue(".env.example must document local Docker environment variables");
        var content = File.ReadAllText(envExamplePath);
        content.Should().Contain("POSTGRES_DB=");
        content.Should().Contain("POSTGRES_USER=");
        content.Should().Contain("MINIO_ROOT_USER=");
    }
}
