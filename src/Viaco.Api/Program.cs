using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Viaco.Api.Health;
using Viaco.Api.Workers;
using Viaco.Modules.Identity.Api;
using Viaco.Modules.Journey.Api;
using Viaco.Modules.Knowledge.Api;
using Viaco.Modules.Management.Api;
using Viaco.Shared.Outbox;
using Viaco.Shared.Tenancy;

namespace Viaco.Api;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddAuthorization();
        builder.Services.AddOpenApi();
        builder.Services.AddHttpClient("HealthChecks");

        builder.Services.Configure<DependencyHealthOptions>(
            builder.Configuration.GetSection(DependencyHealthOptions.SectionName));

        builder.Services.AddCors(options =>
        {
            options.AddPolicy("LocalWebClient", policy =>
            {
                policy.WithOrigins("http://localhost:4200")
                    .AllowAnyHeader()
                    .AllowAnyMethod();
            });
        });

        builder.Services
            .AddIdentityModule(builder.Configuration)
            .AddKnowledgeModule(builder.Configuration)
            .AddJourneyModule(builder.Configuration)
            .AddManagementModule(builder.Configuration);

        var usePostgres = builder.Configuration.GetValue("Database:UsePostgres", false);
        var defaultConn = builder.Configuration.GetConnectionString("DefaultConnection");
        builder.Services.AddDbContext<OutboxDbContext>(options =>
        {
            if (usePostgres && !string.IsNullOrWhiteSpace(defaultConn))
            {
                options.UseNpgsql(defaultConn);
            }
            else
            {
                options.UseInMemoryDatabase("viaco-outbox");
            }
        });
        builder.Services.AddScoped<IOutboxPublisher, EfCoreOutboxPublisher>();
        builder.Services.AddScoped<OutboxProcessor>();
        builder.Services.AddHostedService<OutboxBackgroundWorker>();

        builder.Services.AddHealthChecks()
            .AddCheck<PostgresHealthCheck>("postgres", tags: ["ready"])
            .Add(new HealthCheckRegistration(
                "qdrant",
                sp => new HttpEndpointHealthCheck(
                    sp.GetRequiredService<IHttpClientFactory>(),
                    sp.GetRequiredService<IOptions<DependencyHealthOptions>>(),
                    "Qdrant",
                    sp.GetRequiredService<IConfiguration>()["Qdrant:Endpoint"],
                    "/healthz"),
                failureStatus: HealthStatus.Unhealthy,
                tags: ["ready"]))
            .Add(new HealthCheckRegistration(
                "minio",
                sp => new HttpEndpointHealthCheck(
                    sp.GetRequiredService<IHttpClientFactory>(),
                    sp.GetRequiredService<IOptions<DependencyHealthOptions>>(),
                    "MinIO",
                    sp.GetRequiredService<IConfiguration>()["Minio:Endpoint"],
                    "/minio/health/live"),
                failureStatus: HealthStatus.Unhealthy,
                tags: ["ready"]));

        var app = builder.Build();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.UseCors("LocalWebClient");
            DemoEnvironmentBootstrapper.SeedDevelopmentDemoAsync(app.Services).GetAwaiter().GetResult();
        }

        app.Use(async (context, next) =>
        {
            try
            {
                await next();
            }
            catch (UnauthorizedAccessException ex)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new { error = ex.Message });
            }
            catch (ForbiddenAccessException ex)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new { error = ex.Message });
            }
        });

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = _ => false,
            ResponseWriter = HealthCheckResponseWriter.WriteJsonResponseAsync
        });

        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains("ready"),
            ResponseWriter = HealthCheckResponseWriter.WriteJsonResponseAsync
        });

        app.MapHealthChecks("/health", new HealthCheckOptions
        {
            ResponseWriter = HealthCheckResponseWriter.WriteJsonResponseAsync
        });

        app.MapIdentityEndpoints();
        app.MapKnowledgeEndpoints();
        app.MapJourneyEndpoints();
        app.MapManagementEndpoints();

        app.Run();
    }
}
