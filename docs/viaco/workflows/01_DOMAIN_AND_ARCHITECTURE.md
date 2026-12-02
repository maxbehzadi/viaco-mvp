# 01 — Product understanding, architecture and invariants

## User journeys
- **HR/Onboarding manager**: create/invite employee → set department/team/role/mentor → select versioned path → assign → see scoped progress and blockers → intervene → export/audit.
- **New employee (learner)**: signs in → sees **own** Journey only → company history → products → partners → culture → team/organization → deeply nested technical onboarding → closure; uses VIACO AI with current-step context.
- **Knowledge contributor**: creates text/voice report associated with team/project/feature → reviews transcript and extracted knowledge proposals → submits → sees review status and corrections.
- **Knowledge reviewer**: checks provenance, accuracy, duplicates, privacy, version conflicts → approves/rejects/requests changes → publishes under permitted scope.
- **Technical mentor/lead**: selects feature-specific lessons/exercises, verifies tasks and code/incident evidence, signs off assigned checkpoints; not automatically an organization admin.
- **Industrial technician**: mobile access to authorized, approved machine/asset guidance; voice/field notes; offline drafts and sync; safety warnings and versioned procedures.
- **Tenant IT/admin**: configure identity, org structure, source connectors, deployment, policy, retention, access and audit.

## Knowledge categories and lifecycle
1. **Seed organizational knowledge**: company timeline, management, org chart, teams, products, partners; initial import, later versioned edits; not immutable forever.
2. **Imported technical knowledge**: read-only GitHub/Jira/docs/incident sources, initial historical backfill + incremental events; retain source links, timestamp, source ACL and content hash.
3. **Human experience knowledge**: chat/voice capture → transcription (when necessary) → author correction → structured AI proposal → optional/required specialized reviewer → publish.

**Distinct stores:** original source + immutable source versions and evidence (object storage/DB); relational domain, ACL, revisions and progress (PostgreSQL); disposable semantic/keyword index (Qdrant or equivalent). Reindex never changes the source of truth.

## Module boundaries (MVP target, not observed code)
- Identity/Policy, Organization, Management, Knowledge Core, Connectors/Ingestion, Capture/Review, Journey, AI/Retrieval, Field Operations, Deployment/Operations.
- Prefer modular monolith API with clear service/data ownership, outbox and workers for transcription/embedding/import, unless the code audit demonstrates a better viable alternative.
- Angular/web and optional Flutter/mobile share API contracts, authorization enforcement and curated knowledge versions.

## Entities / relationships
- Tenant `has` users, memberships, teams, organization units, products and partners.
- User `belongs_to` team(s), `holds` role/grant(s); mentor `supports` assignment(s), reviewer `reviews` proposal(s).
- Product `contains` features; feature `implemented_by` source paths/PRs; feature `has` incidents/decisions/knowledge units.
- Capture `authored_by` user, `targets` product/feature/asset, `produces` proposal; proposal `supported_by` evidence, `published_as` knowledge version.
- Journey template `has` template versions; template version `contains` stages → modules → lessons → activities/checkpoints; assignment `pins` template version and learner; progress event `completes` activity/lesson; lesson version `references` knowledge version(s).
- Every source-derived relation has provenance, validity timestamps, tenant and access policy; AI-inferred links need confidence and approval policy.

## Non-negotiable invariants
- Deny-by-default tenant and resource scoped access; **role alone is not sufficient**. Backend authorizes each query and assistant retrieval, not just UI.
- Learner never receives management access by virtue of Journey enrollment.
- Contributor may draft a report only if explicitly granted; no automatic publication; no reviewer power from authorship.
- Learner may also be contributor **only through an independent grant**; author cannot self-approve sensitive or high-impact reports.
- Technical content requires exact code/reference commit/version; AI-generated code must be marked example, never presented as repository fact.
- Published knowledge revisions are immutable; updates supersede and retain historical validity. Existing Journey assignments pin a published curriculum version.
- Progress stored as append-only idempotent events; aggregated statistics computed from scoped projections.
- Assistant may retrieve only what the end-user can already access; scope to team/feature/active step, cite evidence, abstain when uncertain.
- SSO support, audit logs, no credentials in prompts/logs, media retention, consent/legal basis, deletion from derived indices, tested backups.
- Mobile offline packages contain only authorized, appropriately scoped, time-bounded information with controlled revocation/sync.

## Key risk areas
- Confusing UI steps with access grants; manually calculating completion metrics; broad semantic search leaking other teams' knowledge; AI hallucinating root cause; importing private repo data into public course content; overwriting completed lessons when content changes; unreviewed safety procedures on devices.
