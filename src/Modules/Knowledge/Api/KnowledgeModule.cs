using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Viaco.Modules.Knowledge.Application.Captures;
using Viaco.Modules.Knowledge.Application.Extraction;
using Viaco.Modules.Knowledge.Application.Rag;
using Viaco.Modules.Knowledge.Application.Review;
using Viaco.Modules.Knowledge.Application.Voice;
using Viaco.Modules.Knowledge.Infrastructure;
using Viaco.Modules.Knowledge.Infrastructure.Rag;
using Viaco.Shared.Knowledge;
using Viaco.Shared.Outbox;
using Viaco.Shared.Rag;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Knowledge.Api;

public static class KnowledgeModule
{
    public const string ModuleName = "Knowledge";

    public static IServiceCollection AddKnowledgeModule(
        this IServiceCollection services,
        IConfiguration? configuration = null)
    {
        var connectionString = configuration?.GetConnectionString("DefaultConnection");
        var usePostgres = configuration?.GetValue("Database:UsePostgres", false) ?? false;

        services.AddDbContext<KnowledgeDbContext>((sp, options) =>
        {
            if (usePostgres && !string.IsNullOrWhiteSpace(connectionString))
            {
                options.UseNpgsql(connectionString);
                options.AddInterceptors(sp.GetRequiredService<TenantRlsConnectionInterceptor>());
            }
            else
            {
                options.UseInMemoryDatabase("viaco-knowledge");
            }
        });

        services.AddScoped<IKnowledgeDataStore>(sp => sp.GetRequiredService<KnowledgeDbContext>());
        services.AddScoped<IPublishedKnowledgeReadStore, PublishedKnowledgeReadStore>();
        services.AddSingleton<IQdrantHybridIndexClient, InMemoryQdrantHybridIndexClient>();
        services.AddScoped<IHydratedRagRetriever, HybridAclRetrievalService>();
        services.AddScoped<IOutboxConsumer, QdrantHybridIndexOutboxConsumer>();
        services.AddSingleton<ISttTranscriptionAdapter, MockSttTranscriptionAdapter>();
        services.AddSingleton<IKnowledgeExtractionAdapter, MockKnowledgeExtractionAdapter>();
        services.AddScoped<CreateCaptureSessionHandler>();
        services.AddScoped<GetCaptureSessionQueryHandler>();
        services.AddScoped<CreateVoiceUploadIntentHandler>();
        services.AddScoped<ConfirmCaptureTranscriptHandler>();
        services.AddScoped<ExtractCaptureCandidateHandler>();
        services.AddScoped<ApproveKnowledgeProposalHandler>();
        services.AddScoped<RejectKnowledgeProposalHandler>();

        return services;
    }

    public static IEndpointRouteBuilder MapKnowledgeEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var captures = endpoints.MapGroup("/api/v1/captures").RequireAuthorization();

        captures.MapPost("/", async (
            HttpRequest httpRequest,
            CreateCaptureRequest request,
            CreateCaptureSessionHandler handler,
            CancellationToken ct) =>
        {
            var headerKey = httpRequest.Headers["Idempotency-Key"].FirstOrDefault();
            var effectiveRequest = string.IsNullOrWhiteSpace(headerKey)
                ? request
                : request with { IdempotencyKey = headerKey };

            var result = await handler.HandleAsync(effectiveRequest, ct);
            return result.CreatedNew
                ? Results.Created($"/api/v1/captures/{result.CaptureId}", result)
                : Results.Ok(result);
        });

        captures.MapGet("/{id:guid}", async (
            Guid id,
            GetCaptureSessionQueryHandler handler,
            CancellationToken ct) =>
        {
            var detail = await handler.HandleAsync(id, ct);
            return detail is null ? Results.NotFound() : Results.Ok(detail);
        });

        captures.MapPost("/{id:guid}/voice-intent", async (
            Guid id,
            CreateVoiceUploadIntentRequest request,
            CreateVoiceUploadIntentHandler handler,
            CancellationToken ct) =>
        {
            try
            {
                var result = await handler.HandleAsync(id, request, ct);
                return result is null ? Results.NotFound() : Results.Ok(result);
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        captures.MapPost("/{id:guid}/transcript", async (
            Guid id,
            ConfirmTranscriptRequest request,
            ConfirmCaptureTranscriptHandler handler,
            CancellationToken ct) =>
        {
            try
            {
                var result = await handler.HandleAsync(id, request, ct);
                return result is null ? Results.NotFound() : Results.Ok(result);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        captures.MapPost("/{id:guid}/extract", async (
            Guid id,
            ExtractCaptureCandidateHandler handler,
            CancellationToken ct) =>
        {
            try
            {
                var result = await handler.HandleAsync(id, ct);
                return result is null ? Results.NotFound() : Results.Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        var knowledgeGroup = endpoints.MapGroup("/api/v1/knowledge").RequireAuthorization();

        knowledgeGroup.MapPost("/proposals/{id:guid}/approve", async (
            Guid id,
            ApproveProposalRequest? request,
            ApproveKnowledgeProposalHandler handler,
            CancellationToken ct) =>
        {
            try
            {
                var result = await handler.HandleAsync(id, request ?? new ApproveProposalRequest(), ct);
                return result is null ? Results.NotFound() : Results.Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        knowledgeGroup.MapPost("/proposals/{id:guid}/reject", async (
            Guid id,
            RejectProposalRequest request,
            RejectKnowledgeProposalHandler handler,
            CancellationToken ct) =>
        {
            try
            {
                var result = await handler.HandleAsync(id, request, ct);
                return result is null ? Results.NotFound() : Results.Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        knowledgeGroup.MapGet("/revisions", async (
            ITenantContext tenantContext,
            RbacAclPolicyGuard guard,
            IPublishedKnowledgeReadStore readStore,
            CancellationToken ct) =>
        {
            guard.EnsureAuthenticated(tenantContext);
            var revisions = await readStore.GetPublishedRevisionsAsync(
                tenantContext.TenantId,
                tenantContext.AclGroups,
                ct);
            return Results.Ok(revisions);
        });

        return endpoints;
    }
}
