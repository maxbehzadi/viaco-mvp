# VIACO MVP DEVELOPMENT STATUS

- **PROJECT_PHASE:** Phase 2 — Knowledge Hub (VIACO Wissenshub)
- **CURRENT_TASK_ID:** T010
- **CURRENT_TASK_FILE:** `.agent/backlog/P2_KNOWLEDGE_HUB/T010_proposal_review_approval_outbox.md`
- **REQUIRED_SKILLS:** `skill-tdd-dotnet.md`, `skill-status-sync.md`
- **BUILD_STATUS:** GREEN
- **LAST_VERIFIED_COMMIT:** feat(T009)
- **LAST_UPDATED_UTC:** 2026-12-01T23:35:30Z

## ACTIVE ENVIRONMENT & STACK
- Backend: .NET 10.0 SDK (net10.0 Web API Modular Monolith, EF Core, PostgreSQL 16 with RLS, Qdrant, MinIO/Local Blob)
- Frontend: Angular 22 (Standalone Components, Signals, Tailwind CSS v4, Vitest)
- Primary UI Language: German (`de`) with English (`en`) technical identifiers/code preserved
- Out of Scope for Web MVP: Flutter mobile app (`viaco-mobile`), autonomous self-healing agents, automated HR hiring/motivation scoring

## TASK QUEUE (ALL 22 ATOMIC TASKS)
- [x] **T001** (`P0_FOUNDATION/T001_repo_docker_setup.md`): Scaffold .NET 9 Modular Monolith solution, Angular 19+ web skeleton, and Docker Compose (PostgreSQL 16, Qdrant, MinIO) with health checks.
- [x] **T002** (`P0_FOUNDATION/T002_tenant_auth_rls_schema.md`): Implement multi-tenant identity, JWT/Demo-Auth claims extractor (ignoring client tenant/user headers), RBAC/ACL policy guard, and EF Core tenant query filters + PostgreSQL RLS.
- [x] **T003** (`P0_FOUNDATION/T003_outbox_worker_skeleton.md`): Create transactional outbox table, domain event envelope, and idempotent background worker with exponential backoff and dead-letter handling.
- [x] **T004** (`P1_ORG_SEED/T004_org_entities_relations_db.md`): Create Organization, Department, Team, Product, Partner, People/Membership, and typed temporal OrgRelations (acyclic REPORTS_TO, MEMBER_OF, MANAGES, OWNS).
- [x] **T005** (`P1_ORG_SEED/T005_org_import_staging_diff_api.md`): Implement POST /api/v1/org/imports and GET /api/v1/org/imports/{id}/diff matching strictly on tenant_id + external_key without auto-merging by name.
- [x] **T006** (`P1_ORG_SEED/T006_org_publish_and_seed_data.md`): Implement POST /api/v1/org/imports/{id}/publish emitting OrgSeedPublished and load realistic VIACO demo seed data (no unverified mock dates treated as fact).
- [x] **T007** (`P2_KNOWLEDGE_HUB/T007_capture_session_db_api.md`): Create CaptureSession and KnowledgeProposal entities with idempotent POST /api/v1/captures and lifecycle states (DRAFT -> SUBMITTED -> TRIAGED -> IN_REVIEW -> APPROVED -> PUBLISHED).
- [x] **T008** (`P2_KNOWLEDGE_HUB/T008_voice_upload_stt_pipeline.md`): Implement encrypted media upload intent, STT worker (with Mock/Live adapter & consent/retention metadata), and editable transcript endpoint POST /api/v1/captures/{id}/transcript.
- [x] **T009** (`P2_KNOWLEDGE_HUB/T009_ai_structured_extraction_schema.md`): Implement schema-validated candidate extraction (Problem, Context, Cause, Solution, Product/Feature, Evidence spans, confidence, PII/secret redaction) treating input as untrusted data.
- [ ] **T010** (`P2_KNOWLEDGE_HUB/T010_proposal_review_approval_outbox.md`): Enforce no-self-approval on high-risk proposals, conflict detection (NEEDS_RECONCILIATION), immutable KnowledgeRevision publishing, and atomic Outbox event creation.
- [ ] **T011** (`P2_KNOWLEDGE_HUB/T011_ui_knowledge_hub_capture.md`): Build Angular Wissenshub ('Erfahrung erfassen') UI with text/voice modes, transcript editor, right-panel 'Erkannte Erkenntnis bestätigen' card, and TDD unit tests.
- [ ] **T012** (`P3_JOURNEY_ENGINE/T012_journey_template_steps_db.md`): Create JourneyTemplate, JourneyStep (7 steps: Über VIACO, Produkte, Partner, Unternehmenskultur, Team & Organisation, Technische Einführung, Abschluss), and content bindings to approved revisions.
- [ ] **T013** (`P3_JOURNEY_ENGINE/T013_assignment_progress_idempotency.md`): Implement role/team assignment with pinned template_version, prerequisite enforcement, and idempotent POST /api/v1/journey/steps/{key}/complete via append-only progress_events.
- [ ] **T014** (`P3_JOURNEY_ENGINE/T014_technical_step6_code_incidents.md`): Implement Step 6 role-specific sub-sections (Product -> Component -> Feature -> Dependencies -> Historical Bugs -> Code refs with file/commit/line range -> Safe first task).
- [ ] **T015** (`P3_JOURNEY_ENGINE/T015_ui_journey_7step_stepper.md`): Build Angular Onboarding Journey UI with left stepper, timeline/lesson renderer, 'Als gelesen markieren' + 'Weiter >', and TDD component tests.
- [ ] **T016** (`P4_AI_MENTOR_RAG/T016_qdrant_hybrid_index_worker.md`): Consume KnowledgeRevisionPublished & SourceDeleted outbox events to maintain Qdrant hybrid index (dense + sparse/BM25) with deterministic point IDs and retry/DLQ.
- [ ] **T017** (`P4_AI_MENTOR_RAG/T017_acl_pre_post_filter_retrieval.md`): Implement pre-retrieval Qdrant tenant+ACL filtering, SQL exact ID / temporal lookup, RRF merge/rerank, and post-retrieval PostgreSQL ACL re-check + source hydration.
- [ ] **T018** (`P4_AI_MENTOR_RAG/T018_mentor_ask_api_citations.md`): Implement POST /api/v1/journey/mentor/ask enforcing step scope + user ACL, anti-prompt-injection, strict citations, 'INSUFFICIENT_EVIDENCE' abstention, and retrieval_audit logging.
- [ ] **T019** (`P4_AI_MENTOR_RAG/T019_ui_right_panel_mentor.md`): Build right-panel 'VIACO AI' mentor chat widget with clickable 'Quelle:' citation drawer/cards, warnings for superseded facts, and TDD tests.
- [ ] **T020** (`P5_MANAGEMENT_HUB/T020_management_kpi_read_models.md`): Build event-driven management read models and GET /api/v1/management/metrics derived strictly from append-only progress_events within manager scope.
- [ ] **T021** (`P5_MANAGEMENT_HUB/T021_onboarding_list_detail_api.md`): Implement GET /api/v1/management/onboardings, POST /api/v1/journeys/assignments, PUT /api/v1/assignments/{id}/mentor (revoking stale mentor assistant context), and access grants.
- [ ] **T022** (`P5_MANAGEMENT_HUB/T022_ui_management_hub.md`): Build Angular 'Onboarding Hub' ('Mitarbeiter im Onboarding') table, KPI strip, right-hand employee detail + 7-step checklist + qualitative indicators, and E2E/unit tests.

## COMPLETED ARTIFACTS LOG
- `T000`: Initialized architecture rules, UI design system, skills, and 22-task backlog.
- `T001`: Completed .NET Modular Monolith (`Viaco.slnx`, `src/Viaco.Api/`, `src/Viaco.Shared/`, `src/Modules/{Identity,Knowledge,Journey,Management}/{Domain,Application,Infrastructure,Api}`), health check endpoints (`/health`, `/health/live`, `/health/ready` in `src/Viaco.Api/Health/`), Docker Compose (`docker-compose.yml`, `.env.example` for PostgreSQL 16, Qdrant, MinIO), Angular 22 + Tailwind v4 web shell (`web/src/app/`, `web/proxy.conf.json`), `.gitignore`, and TDD test suites (`tests/Viaco.Api.Tests/`, `tests/Modules/*.Tests/`, `web/src/app/**/*.spec.ts`).
- `T002`: Implemented multi-tenant claims context (`src/Viaco.Shared/Tenancy/`), `ClaimsContextExtractor` & `DemoPersonaDirectory` (`src/Modules/Identity/Application/Auth/`), `TenantUser` (`src/Modules/Identity/Domain/`), `IdentityDbContext` with global `TenantId` query filter + PostgreSQL RLS policy & `TenantRlsConnectionInterceptor` (`src/Modules/Identity/Infrastructure/`), `ViacoAuthenticationHandler` (`src/Modules/Identity/Api/`), `/api/v1/identity/me` & `/api/v1/identity/manager-check`, and TDD security tests (`tests/Modules/Identity.Tests/TenantAuthRlsTests.cs`, `tests/Viaco.Api.Tests/TenantIsolationApiTests.cs`).
- `T003`: Implemented transactional outbox (`src/Viaco.Shared/Outbox/OutboxContracts.cs`, `OutboxDbContext.cs`, `OutboxProcessor.cs`), background worker (`src/Viaco.Api/Workers/OutboxBackgroundWorker.cs`), host DI wiring (`src/Viaco.Api/Program.cs`), and TDD tests (`tests/Viaco.Api.Tests/OutboxWorkerTests.cs`).
- `T004`: Implemented canonical org entities (`Organization`, `Department`, `Team`, `Product`, `Partner`, `Person`, `OrgMembership`), strict canonical temporal `OrgRelation` & acyclic `REPORTS_TO` graph validator (`src/Modules/Identity/Domain/Org/`), EF Core tenant-filtered mappings (`IdentityDbContext.cs`), and TDD tests (`tests/Modules/Identity.Tests/OrgEntitiesRelationsTests.cs`).
- `T005`: Implemented org import staging & strict `(TenantId, EntityType, ExternalKey)` diff engine (`src/Modules/Identity/Domain/Org/OrgImportBatch.cs`, `src/Modules/Identity/Application/Org/IOrgDataStore.cs`, `OrgImportHandlers.cs`), endpoints `POST /api/v1/org/imports` and `GET /api/v1/org/imports/{id}/diff` (`IdentityModule.cs`), and TDD tests (`tests/Modules/Identity.Tests/OrgImportStagingDiffTests.cs`, `tests/Viaco.Api.Tests/OrgImportApiTests.cs`).
- `T006`: Implemented `PublishOrgImportCommandHandler` & `ViacoDemoOrgSeeder` (`src/Modules/Identity/Application/Org/OrgPublishHandlers.cs`) emitting `OrgSeedPublished` to transactional outbox with `ValidFromUtc = null` for unknown dates, mapped `POST /api/v1/org/imports/{id}/publish` & `POST /api/v1/org/seed-demo` (`IdentityModule.cs`), and verified with TDD tests (`tests/Modules/Identity.Tests/OrgPublishAndSeedDataTests.cs`, `tests/Viaco.Api.Tests/OrgImportApiTests.cs`).
- `T007`: Implemented `CaptureSession`, `KnowledgeProposal`, and strict `KnowledgeLifecycleState` machine (`src/Modules/Knowledge/Domain/KnowledgeLifecycle.cs`), `IKnowledgeDataStore` & idempotent capture handlers (`src/Modules/Knowledge/Application/Captures/`), `KnowledgeDbContext` with tenant query filters (`Infrastructure/`), `POST /api/v1/captures` & `GET /api/v1/captures/{id}` (`KnowledgeModule.cs`), and TDD tests (`tests/Modules/Knowledge.Tests/CaptureSessionLifecycleTests.cs`, `tests/Viaco.Api.Tests/KnowledgeCapturesApiTests.cs`).
- `T008`: Implemented encrypted voice upload intent, GDPR voice consent enforcement, `ISttTranscriptionAdapter` / `MockSttTranscriptionAdapter`, raw audio purge on transcript confirmation (`src/Modules/Knowledge/Application/Voice/VoiceSttHandlers.cs`, `KnowledgeLifecycle.cs`), `POST /api/v1/captures/{id}/voice-intent` & `POST /api/v1/captures/{id}/transcript` (`KnowledgeModule.cs`), and TDD tests (`tests/Modules/Knowledge.Tests/VoiceUploadSttPipelineTests.cs`, `tests/Viaco.Api.Tests/KnowledgeCapturesApiTests.cs`).
- `T009`: Implemented `PiiSecretRedactor` & anti-prompt-injection boundary (`src/Modules/Knowledge/Application/Extraction/PiiSecretRedactor.cs`), schema-validated extraction stripping unverified root causes lacking `EvidenceId` (`KnowledgeExtractionHandlers.cs`), `POST /api/v1/captures/{id}/extract` (`KnowledgeModule.cs`), and TDD tests (`tests/Modules/Knowledge.Tests/AiStructuredExtractionTests.cs`, `tests/Viaco.Api.Tests/KnowledgeCapturesApiTests.cs`).

## KNOWN BLOCKERS / DEMO NOTES
- Use deterministic Mock/Live adapter toggle (`AiGateway:Mode=Mock|Live`) so client demos run reliably offline or with configured EU/local endpoints.
