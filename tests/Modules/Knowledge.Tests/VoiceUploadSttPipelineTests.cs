using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Viaco.Modules.Knowledge.Application.Captures;
using Viaco.Modules.Knowledge.Application.Voice;
using Viaco.Modules.Knowledge.Domain;
using Viaco.Modules.Knowledge.Infrastructure;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Knowledge.Tests;

public sealed class VoiceUploadSttPipelineTests
{
    private static KnowledgeDbContext CreateDb(string dbName, ITenantContext tenantCtx)
    {
        var options = new DbContextOptionsBuilder<KnowledgeDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new KnowledgeDbContext(options, tenantCtx);
    }

    [Fact]
    public async Task VoiceUploadIntent_WithoutConsent_ThrowsAndDoesNotCreateMediaIntent()
    {
        var tenantId = Guid.NewGuid();
        var tenantCtx = new MutableTenantContext();
        tenantCtx.Set(new TenantContextSnapshot(true, tenantId, Guid.NewGuid(), ViacoRoles.Engineer, new HashSet<string>(["team:platform"])));

        await using var db = CreateDb($"voice-noconsent-{Guid.NewGuid()}", tenantCtx);
        var guard = new RbacAclPolicyGuard();
        var createHandler = new CreateCaptureSessionHandler(db, tenantCtx, guard);
        var created = await createHandler.HandleAsync(new CreateCaptureRequest(CaptureChannel.Voice, "", "voice-k1"));

        var stt = new MockSttTranscriptionAdapter();
        var intentHandler = new CreateVoiceUploadIntentHandler(db, tenantCtx, guard, stt);

        await intentHandler.Invoking(h => h.HandleAsync(created.CaptureId, new CreateVoiceUploadIntentRequest(
            FileName: "bug-note.webm",
            ContentType: "audio/webm",
            VoiceConsentGranted: false,
            DurationSeconds: 24)))
            .Should().ThrowAsync<ArgumentException>()
            .WithMessage("*consent*");
    }

    [Fact]
    public async Task VoiceIntentAndTranscriptConfirmation_TranscribesAllowsEditTransitionsToSubmittedAndPurgesRawAudio()
    {
        var tenantId = Guid.NewGuid();
        var tenantCtx = new MutableTenantContext();
        tenantCtx.Set(new TenantContextSnapshot(true, tenantId, Guid.NewGuid(), ViacoRoles.Engineer, new HashSet<string>(["team:platform"])));

        await using var db = CreateDb($"voice-ok-{Guid.NewGuid()}", tenantCtx);
        var guard = new RbacAclPolicyGuard();
        var createHandler = new CreateCaptureSessionHandler(db, tenantCtx, guard);
        var created = await createHandler.HandleAsync(new CreateCaptureRequest(CaptureChannel.Voice, "", "voice-k2"));

        var intentHandler = new CreateVoiceUploadIntentHandler(db, tenantCtx, guard, new MockSttTranscriptionAdapter());
        var intent = await intentHandler.HandleAsync(created.CaptureId, new CreateVoiceUploadIntentRequest(
            FileName: "incident.webm",
            ContentType: "audio/webm",
            VoiceConsentGranted: true,
            DurationSeconds: 18));

        intent.Should().NotBeNull();
        intent!.EncryptionAlgorithm.Should().Be("AES-256-GCM");
        intent.RetentionPolicy.Should().Be("PURGE_ON_TRANSCRIPT_CONFIRM");
        intent.DraftTranscript.Should().NotBeNullOrWhiteSpace();

        var sessionBefore = await db.CaptureSessions.SingleAsync(c => c.Id == created.CaptureId);
        sessionBefore.AudioStorageUri.Should().NotBeNullOrWhiteSpace();
        sessionBefore.VoiceConsentGrantedAtUtc.Should().NotBeNull();

        var confirmHandler = new ConfirmCaptureTranscriptHandler(db, tenantCtx, guard);
        var confirmed = await confirmHandler.HandleAsync(created.CaptureId, new ConfirmTranscriptRequest(
            EditedTranscript: "Bei Checkout-Retries trat ein PostgreSQL Deadlock auf; Lösung: Lock-Timeout auf 2000ms begrenzen."));

        confirmed.Should().NotBeNull();
        confirmed!.State.Should().Be(KnowledgeLifecycleState.SUBMITTED);
        confirmed.AudioBlobPurged.Should().BeTrue();

        var sessionAfter = await db.CaptureSessions.SingleAsync(c => c.Id == created.CaptureId);
        sessionAfter.AudioStorageUri.Should().BeNull();
        sessionAfter.AudioBlobPurgedAtUtc.Should().NotBeNull();
        sessionAfter.RawText.Should().Contain("Lock-Timeout");
    }
}
