# 24 — Initial repository audit checklist (read-only)

Audit only after repository access is provided. Distinguish **observed** from **proposed** behavior.

- [ ] Inventory monorepo/packages and actual versions (frontend/backend/mobile/worker/build tooling).
- [ ] Identify running routes/screens for Management, Knowledge Hub, Journey, AI assistant and mobile.
- [ ] Inspect schema, migrations, data seeding, fixtures and backup/deployment configs.
- [ ] Map authentication, per-tenant and per-resource authorization including negative cases.
- [ ] Map organization/team/user/membership data and management assignment/progress flows.
- [ ] Identify Knowledge Capture chat/voice, STT, review approval, versioning and evidence lifecycle.
- [ ] Identify external connectors (GitHub/Jira), incremental sync, idempotency, source ACLs, deletions and revocations.
- [ ] Identify retrieval/indexing, prompts, knowledge provenance, model gateway and sensitive-data egress.
- [ ] Inspect Journey structure and whether technical content supports nested 100+ activities with versioning and assessments.
- [ ] Inspect client-side/backend boundaries, validation, error states, observability and audit trails.
- [ ] Identify tests/CI, accessible dev setup, security issues and documented failure states.
- [ ] Compare actual capabilities with mockups and four authored design documents, marking missing/unverified claims explicitly.
- [ ] Produce repo inventory, code-evidence-backed findings, task map, dependency order, security issues and open decisions in `docs/viaco/audit/`.
- [ ] Make no app code edits; no deployment or customer data access.
