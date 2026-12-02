# 05 — Knowledge systems: organizational seed, daily capture, technical sources

## K0 — Shared knowledge and organization foundation
- [ ] **ORG-01** Canonical entities: tenant, organization, location, department, team, reporting line, people, roles, product, partner, feature. **Accept:** stable IDs/effective dates.
- [ ] **ORG-02** Define relationship types (`belongs_to`, `reports_to`, `owns`, `works_on`, `partner_of`, `contains_feature`). **Accept:** FK, provenance and temporal validity.
- [ ] **ORG-03** Build manual initial company-history import with structured chapters/milestones. **Accept:** preview + validation; reject missing source/owner.
- [ ] **ORG-04** Import org chart with manager relationships and cycle detection. **Accept:** cannot create self-reporting loops.
- [ ] **ORG-05** Import products/partners with confidentiality scope and owner. **Accept:** restricted partner info hidden from ungranted users.
- [ ] **ORG-06** Draft → review → publish first organizational knowledge snapshot. **Accept:** published version immutable.
- [ ] **ORG-07** Allow later amendments with supersedes/effective dates. **Accept:** historical timeline preserved.
- [ ] **ORG-08** Create source provenance and citation links for seed claims. **Accept:** assistant answers cite published authoritative versions.
- [ ] **ORG-09** Implement tenant-specific visible chapter selection. **Accept:** learner sees only published authorized segments.

## K1 — Knowledge Core platform
- [ ] **KN-01** Implement canonical source/version/evidence/knowledge unit tables. **Accept:** source hash and immutable versions.
- [ ] **KN-02** Define visibility + ACL policy stored with source/version/unit. **Accept:** ACL enforced before retrieval.
- [ ] **KN-03** Define statement lifecycle: draft/verified/disputed/superseded, plus proposal review states. **Accept:** valid transition graph.
- [ ] **KN-04** Add uniqueness/idempotency and optimistic concurrency for review/edit. **Accept:** two reviewers cannot silently overwrite.
- [ ] **KN-05** Define relation evidence and feature mapping confidence. **Accept:** inferred links distinguish verified links.
- [ ] **KN-06** Implement outbox events and retry/dead-letter processing. **Accept:** publication and indexing eventually converge.
- [ ] **KN-07** Implement audit logging with privacy-safe actor/action/resource/diff. **Accept:** no raw audio or secret values in audit.
- [ ] **KN-08** Implement soft-delete, legal retention, derived-index purge and reindex. **Accept:** deletion test across DB/blob/vector.

## K2 — Chat and voice Capture (Knowledge Hub screenshot)
- [ ] **CAP-01** Add `capture.create` grant independent of Journey and reader grants. **Accept:** learner without grant denied.
- [ ] **CAP-02** Text draft editor with product/project/feature/team selection. **Accept:** scoped taxonomy and unsaved draft recovery.
- [ ] **CAP-03** Capture submit API with idempotency and attachment metadata. **Accept:** duplicate submission no duplicate report.
- [ ] **CAP-04** Voice recording UI with duration/size limits, pause/retry and permission fallback. **Accept:** keyboard + mobile browser handling.
- [ ] **CAP-05** Secure media upload intent, encrypted object storage and malware/type checks. **Accept:** disallowed file rejected and no public blob URL.
- [ ] **CAP-06** Async STT worker with retry/dead letter, language tagging. **Accept:** recording becomes editable transcript.
- [ ] **CAP-07** Allow author to edit/correct transcript before extraction. **Accept:** original audio/transcript version retained per policy.
- [ ] **CAP-08** Structured extraction for problem/context/root cause hypothesis/action/outcome/code refs/safety. **Accept:** JSON-schema validation; uncertain fields labeled.
- [ ] **CAP-09** Author review/confirm/edit AI proposal. **Accept:** confirmation does **not** publish automatically unless explicit low-risk policy permits.
- [ ] **CAP-10** Duplicate/similarity candidate view across visible knowledge. **Accept:** avoid duplicate publication, no forbidden snippets leaked.
- [ ] **CAP-11** Reviewer queue filtered by domain and grant. **Accept:** no review of other tenant/team.
- [ ] **CAP-12** Approve/reject/request clarification with reason. **Accept:** transition and reviewer evidence recorded.
- [ ] **CAP-13** Separation-of-duties for sensitive technical/safety content. **Accept:** author cannot approve own high-impact report.
- [ ] **CAP-14** Publish approved version and trigger index update. **Accept:** audit and source lineage intact.
- [ ] **CAP-15** My Contributions list and status timeline. **Accept:** author sees own drafts and decisions, not others'.
- [ ] **CAP-16** Process PII/secrets redaction, consent and media retention. **Accept:** sample secrets never enter LLM prompt/index.
- [ ] **CAP-17** Build negative authorization, concurrency and transcript error E2E tests. **Accept:** publish gate not bypassable.

## K3 — Historical technical knowledge connectors
- [ ] **ING-01** Common connector interface for pagination, backfill, delta sync, source ACL and cursors. **Accept:** same domain contract across providers.
- [ ] **ING-02** GitHub App installation & minimal read scopes. **Accept:** app permissions tested and repo selection honored.
- [ ] **ING-03** GitHub initial backfill of repo metadata, files, issues, PRs, reviews, commits, releases. **Accept:** count reconciliation and checkpoint resume.
- [ ] **ING-04** Verify webhook signature, replay protection and idempotent event dispatch. **Accept:** invalid and replayed events rejected.
- [ ] **ING-05** Resolve PR↔issue↔commit↔file relations with stable IDs. **Accept:** citations map to true source and SHA.
- [ ] **ING-06** Jira read-only issue/comment/history ingestion. **Accept:** issue links and confidentiality preserved.
- [ ] **ING-07** Markdown/OpenAPI/ADR/docs import with revision history. **Accept:** unsupported formats visible as failures.
- [ ] **ING-08** Per-source ACL mapping, deletion/update propagation and stale cursor handling. **Accept:** denied repo never retrievable.
- [ ] **ING-09** Chunk code semantically (symbols/files/versions) and prose by sections. **Accept:** line references preserved.
- [ ] **ING-10** Feature mapping using labels/path/issue/PR/manual confirmation, many-to-many. **Accept:** ambiguous mappings explicitly unresolved.
- [ ] **ING-11** Generate evidence-based knowledge units, confidence and contradictions. **Accept:** no assumed root cause without evidence.
- [ ] **ING-12** Human confirmation for risky architectural claims/decisions. **Accept:** unsupported claims stay draft.
- [ ] **ING-13** Ingestion health monitor: sync lag, failures, permissions, freshness and costs. **Accept:** operators can retry and diagnose.
- [ ] **ING-14** Create backfill/delta/missing-resource/mass-delete integration suite. **Accept:** resumability and purge proven.

## Knowledge gate
A scoped employee can submit text/voice; a separate authorized reviewer can publish; a learner can search approved knowledge that they have permission to see; historical source material remains traceable and retractable.
