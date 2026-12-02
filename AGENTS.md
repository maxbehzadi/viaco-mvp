# VIACO — Codex repository instructions (v1.1)

## Product and authority
VIACO is an enterprise knowledge and onboarding product: organizational and technical knowledge, approved chat/voice capture, Management, deeply nested Journey, contextual AI assistant, industrial mobile, and SaaS/private-cloud/on-prem deployment.
The workflow package under `docs/viaco/workflows/` is the **planning baseline**, not evidence that the current repository implements anything. Real source code and tests establish actual behavior. Never fabricate missing files, functionality, evidence, or passing tests.

## Mandatory execution order
1. **Before implementation:** complete a read-only repository audit using `docs/viaco/workflows/20_CODEX_PROMPT_LIBRARY.md` (AUDIT-01). Do not edit application source, install packages, migrate databases or deploy during the audit. Audit reports may be written under `docs/viaco/audit/`.
2. Reconcile workflow tasks with actual code, record gaps, dependencies, and reusable implementations.
3. Implement ONE explicitly selected, small task ID per session, including focused tests; update status/evidence; stop. Do not autonomously start the next task.
4. First major user-facing module is Management, after the minimum identity/authorization/org foundations. Then knowledge capture and ingestion, Journey and assistant; mobile/deployment are driven by pilot requirements.

## Token-efficient context loading
- Start with `docs/viaco/workflows/CURRENT_TASK.md`, then read only the task-specific backlog, relevant permissions/architecture sections, and affected code.
- Initial audit is an exception: read the short orientation, permission matrix, audit checklist and supporting blueprints selectively; use targeted directory/symbol searches rather than dumping the repository.
- Do not read all 26+ workflow files per task; do not reread unchanged full blueprints or duplicate old analysis. Preserve useful findings in task/decision logs.
- Search filenames and symbols first; open minimal file ranges. Avoid large speculative plans, unrelated refactors, repeated failed commands or dependencies without need.
- Never reduce required security, data-integrity or regression checks merely to save tokens.

## Authorization and data
- Deny by default; enforce authorization on backend and in retrieval. Roles and resource scope are separate. Learner != manager, learner != contributor, contributor != reviewer != publisher.
- Every tenant-scoped query, source sync, index, cache and assistant retrieval must enforce tenant/source/resource access. AI assistant has no greater permissions than its user.
- Source-backed, approved, revisioned knowledge with evidence is authoritative; Qdrant is an index, not the source of truth. No invented code behavior, root causes or citations.
- Journey has seven high-level UX phases but may contain hundreds of versioned, nested technical learning activities; do not hardcode a seven-record curriculum.
- No production access, destructive migrations, external customer-data transmission, or deployment without explicit authorization.

## Engineering
Prefer the audited existing stack and reusable patterns. Modular monolith, PostgreSQL, Qdrant, object storage and async workers are reference architecture, **not an authorization to rewrite** existing implementation. Keep API compatibility or document approved migrations. Run focused tests plus boundary regression tests when needed, including negative permissions, tenant isolation, idempotency, stale knowledge and failure recovery.

## Local/cloud model execution
Local LM Studio service: `http://192.168.1.70:1234/v1` (LAN, availability must be checked). Approved candidate models: `qwen2.5-coder-7b-instruct` for small coding, `deepseek/deepseek-r1-0528-qwen3-8b` for bounded reasoning, `google/gemma-4-e4b` for summaries. `qwen3.5-4b-3d-coder` is for 3D animation and **excluded** from VIACO development. Cloud Codex is preferred for complex security/architecture/cross-module changes. This policy does **not** automatically switch running model sessions; actual provider is chosen by CLI profile or external orchestrator. Never store API keys in the repository. See `docs/viaco/workflows/22_LOCAL_MODEL_ROUTING.md`.

## Required completion report
Task ID/status; changed paths; test commands and actual outcomes; permissions/tenant negative tests where applicable; blockers/decisions; updated task ledger; one recommended next task. Routine reports <=150 words. Stop after the selected task.


## Reasoning and Model Fallback Policy

### Model selection
- Qwen2.5-Coder 7B: Isolated, low-risk coding tasks.
- DeepSeek R1 8B: Reasoning, investigation and planning.
- Gemma 4 E4B: Documentation and summarization.
- Cloud Codex: Complex engineering, high-risk changes and final verification.
- Never use the 3D animation model for VIACO.

### Fallback behavior
1. Select the model based on task complexity before execution.
2. Do not assume a model is compatible with autonomous tool use until tested.
3. When a local model is unavailable, retry once after verifying connectivity.
4. When a model fails acceptance tests, allow one targeted correction attempt.
5. If the task still fails, stop and prepare a concise escalation report.
6. Transfer the task ID, relevant files, decisions, errors and test results to the fallback session.
7. Do not automatically send private customer data to cloud providers.
8. Do not automatically incur paid API charges without authorization.
9. Never silently change models or claim a fallback occurred when it did not.
10. Record the model, provider, failure reason and final result in TASK_STATUS.md.

### Important
AGENTS.md defines routing policy; actual model switching must be performed by an approved CLI profile, script or gateway.

## Mandatory Execution Rule

When assigned an authorized task:

- Execute the task immediately using available tools.
- Do not merely repeat or summarize the user's instructions.
- Do not respond with an implementation plan instead of executing.
- Do not ask for confirmation when the required steps are already defined.
- Report actual findings with file paths and evidence.
- Never claim to have inspected files unless tools were successfully used.
- If tools are unavailable, report the limitation explicitly.
- Stop only when the task is completed or a genuine blocker is encountered.

For repository audits, the output must contain verified findings, not proposed future activities.