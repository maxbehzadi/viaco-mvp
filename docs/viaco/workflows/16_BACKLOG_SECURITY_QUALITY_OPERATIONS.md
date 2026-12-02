# 16 — Security, compliance, CI, operations, release, pilot and support
> **Status:** target requirements pending repository audit. These tasks extend, not replace, IDs 04–07. Implementation is always one task per Codex run.

## S0 — Security/privacy threat model
- [ ] **SEC-01** Document data classification and flow per mode including prompts, audio, code, HR, keys and telemetry. **Accept:** Every data flow has owner, legal basis to assess and retention policy.
- [ ] **SEC-02** Threat-model tenant breakout, broken object auth, prompt injection, poisoned sources and insider misuse. **Accept:** Mitigations and validation tests linked to tasks.
- [ ] **SEC-03** Audit secret storage, key rotation, TLS, encryption at rest and backup encryption. **Accept:** No plaintext credentials in repo/log.
- [ ] **SEC-04** Define access revocation and purge propagation SLAs across Postgres, vector, blobs, cache and offline packs. **Accept:** Revocation scenario proven end-to-end.
- [ ] **SEC-05** Define minimization, privacy notice, consent where required, retention and deletion export policies. **Accept:** Operational DSR test has evidence.
- [ ] **SEC-06** Define tenant separation in audit logs, administrative support access and break-glass procedure. **Accept:** Support access time-limited, approved and logged.
- [ ] **SEC-07** Review upload security, malicious SVG/PDF, audio content and filename/path traversal. **Accept:** Payload tests do not cause code execution or storage escape.
- [ ] **SEC-08** Conduct dependency/license/SBOM scanning and CVE triage. **Accept:** Critical unmitigated issue blocks release.
- [ ] **SEC-09** Review user activity analytics for GDPR/employment sensitivity and works council relevance. **Accept:** Pilot scope excludes unapproved behavioral profiling.

## S1 — Test strategy and CI/CD
- [ ] **TST-01** Define unit, integration, contract, end-to-end, load and threat test tiers with ownership. **Accept:** Each task points to at least one automated test.
- [ ] **TST-02** Add database integration harness with isolated tenant fixtures and reversible migrations. **Accept:** Fresh test DB created and discarded safely.
- [ ] **TST-03** Create policy matrix as table-driven allow/deny tests for every endpoint. **Accept:** Journeylearner, contributor, reviewer, mentor and manager cross-tests pass.
- [ ] **TST-04** Add failover cases: DB, queue, object, vector, model, webhook, STT and mobile network. **Accept:** No silent loss or duplicate publish.
- [ ] **TST-05** Implement performance baselines for 200+ Journey tasks, management dashboard, ingestion and retrieval. **Accept:** Thresholds reported, not guessed.
- [ ] **TST-06** Create browser E2E journeys for all three provided page designs and deep linking. **Accept:** Real API + auth fixture exercised.
- [ ] **TST-07** Add CI required checks, artifact generation and protected branch rules. **Accept:** Release cannot bypass critical test gate.
- [ ] **TST-08** Add migration compatibility and rollback/recover dry run as release prerequisite. **Accept:** Test data preserved after failed release.
- [ ] **TST-09** Define reproducible accessibility check for management, capture, Journey and mobile critical flows. **Accept:** Keyboard and screen reader evidence stored.

## S2 — Pilot operations and acceptance
- [ ] **OPS-01** Define pilot tenant intake, success metrics, scope, participants and source access approvals. **Accept:** Signed UAT checklist distinguishes software from industrial track.
- [ ] **OPS-02** Create provisioning/health/status screen for installation and onboarding job stages. **Accept:** Administrator sees progress and actionable errors.
- [ ] **OPS-03** Define service-level objectives for API latency, sync freshness, search, STT and availability. **Accept:** Metrics measurable per deployment mode.
- [ ] **OPS-04** Set monitoring for error rate, queue lag, indexing mismatch, backups, tenant quota and model outage. **Accept:** Alerts have owner, severity and runbook.
- [ ] **OPS-05** Set backups, recovery drills and immutable evidence for restore, RPO/RTO. **Accept:** Real restore run completed against isolated environment.
- [ ] **OPS-06** Create migration and upgrade order with no unsupported direct DB edits. **Accept:** Preflight, smoke and rollback instructions validated.
- [ ] **OPS-07** Define customer admin training, handover, roles, knowledge authoring and support escalation. **Accept:** Pilot operator completes documented scenario independently.
- [ ] **OPS-08** Create incident/security response, emergency access revocation and defect triage workflow. **Accept:** Critical incident drill completed.
- [ ] **OPS-09** Define go/no-go signoff by Product, Engineering, Security and customer IT. **Accept:** Blocker list closed or signed exception recorded.
- [ ] **OPS-10** Capture pilot feedback and backlog changes while preserving existing task ID traceability. **Accept:** New tasks have owner, evidence and explicit scope.
