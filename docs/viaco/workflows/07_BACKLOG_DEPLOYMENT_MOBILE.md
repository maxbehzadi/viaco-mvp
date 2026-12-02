# 07 — Deployment, industrial mobile, operations, quality backlog

## D0 — Deployment discovery and invariant design
- [ ] **DEP-01** Detect deployment requirements: data residency, on-prem/cloud, outbound access, SSO, customer-managed keys, backups, RPO/RTO, GPU/LLM constraints. **Accept:** documented pilot intake form.
- [ ] **DEP-02** Define reproducible environment configuration and secrets contracts. **Accept:** same application artifacts run in two target environments.
- [ ] **DEP-03** Define Docker Compose minimum pilot stack: reverse proxy, API, workers, PostgreSQL, vector index, object storage, model gateway; no secrets committed. **Accept:** isolated clean-host smoke test.
- [ ] **DEP-04** Separate runtime AI providers behind gateway: local-only vs permitted cloud model; STT and embedding providers configurable. **Accept:** local-only mode no customer-data egress.
- [ ] **DEP-05** Define TLS, internal DNS, service identities, ports, network policies and OIDC/SSO. **Accept:** security review and test matrix.
- [ ] **DEP-06** Define migrations, schema version compatibility, app rolling restart and rollback/recover strategy. **Accept:** rehearsed migration on test snapshot.
- [ ] **DEP-07** Add health/readiness probes for API, DB, vector, queue, model gateway and workers. **Accept:** degraded dependency visibly reported.
- [ ] **DEP-08** Implement backups for DB, objects and configuration, including index rebuild; test restore. **Accept:** agreed RPO/RTO demonstrated, not promised.
- [ ] **DEP-09** Add redacted structured logs, traces and audit reporting. **Accept:** no tokens, personal voice files or private code leaked to logs.
- [ ] **DEP-10** Define signed/pinned artifacts, SBOM, dependency scanning and offline image packaging option. **Accept:** reproducible versioned release manifest.
- [ ] **DEP-11** Implement controlled customer initialization: first admin, organization seed, access policy, connector setup. **Accept:** fresh tenant becomes usable without manual SQL.
- [ ] **DEP-12** Prepare install/upgrade/uninstall runbooks, incident response and data export/deletion. **Accept:** customer IT can rehearse handover.
- [ ] **DEP-13** Validate same domain behaviors on SaaS and on-prem (authentication, capture, approvals, Journey, ACL, retrieval). **Accept:** repeatable acceptance suite.
- [ ] **DEP-14** Define metering/licensing boundaries without exposing internal service operations to cloud by default. **Accept:** local-only mode still operates according to license contract.

## F0 — Industrial mobile pilot
- [ ] **MOB-01** Identify device, OS, connectivity, hands/gloves requirements and safety constraints with pilot customer. **Accept:** device and workflow matrix.
- [ ] **MOB-02** Implement employee sign-in/token renewal on mobile with tenant and device scope. **Accept:** revoked account/device loses access at sync.
- [ ] **MOB-03** List approved machine/asset/product/feature knowledge and scoped search. **Accept:** no unauthorized machine data.
- [ ] **MOB-04** Implement technician knowledge card and step-by-step runbook viewer with version and safety warnings. **Accept:** old procedures clearly marked.
- [ ] **MOB-05** Implement voice/text report capture, attachment policy, editable transcript and submit workflow. **Accept:** no direct publish without approval.
- [ ] **MOB-06** Support encrypted offline drafts with per-device expiry/remote revocation policy. **Accept:** offline report survives app restart.
- [ ] **MOB-07** Implement idempotent retry/sync and conflict handling for drafts. **Accept:** double-sync never publishes duplicates.
- [ ] **MOB-08** Support approved offline read pack with expiry/version stamp. **Accept:** unapproved/currently revoked knowledge not included in newly synced pack.
- [ ] **MOB-09** Define UI for no-connectivity, STT unavailable, upload failure and resume. **Accept:** clear recovery and no silent data loss.
- [ ] **MOB-10** Add mobile-specific security tests and restricted telemetry. **Accept:** device loss and stale authorization scenarios covered.

## Q0 — Product quality gates
- [ ] **QA-01** Build contract/integration test harness against ephemeral DB, vector and object store.
- [ ] **QA-02** Test role+resource ACLs including two tenants and private team resources.
- [ ] **QA-03** Test duplicate webhook/voice/approval/progress events and conflict retries.
- [ ] **QA-04** Test source revocation and derived index purge.
- [ ] **QA-05** Test 100–200-step Journey pagination, completion weights and blocked prerequisites.
- [ ] **QA-06** Test prompt injection/unauthorized assistant retrieval and exact code citations.
- [ ] **QA-07** Test backup restore and no-data-egress local-only environment.
- [ ] **QA-08** Execute industrial UAT: offline notes, secure sync, readable runbook, failed-network recovery.
