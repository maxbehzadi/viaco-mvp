# VIACO — Product-to-Code Workflow Pack (Pre-Audit v1.0)

**Status:** Planning baseline only. Repository has NOT been provided or inspected. Do not equate any previous proposal or UI mockup with implemented code.

## Source of truth and traceability
1. `VIACO_Knowledge_Extraction_Implementation_Guide_FA` — GitHub/Jira ingestion, source evidence, feature mapping, hybrid retrieval.
2. `VIACO_Journey_Organizational_Knowledge_Technical_Blueprint_FA` — initial organizational seed, daily capture/approval, seven-step Journey and contextual AI.
3. `VIACO_Deployment_OnPrem_Playbook_FA` — cloud/private/on-prem choices and deployment readiness.
4. `VIACO_MVP_Modules_System_Architecture_FA` — modular backend, management, capture, Journey, mobile, shared events.
5. Actual mockups: `viaco-managemnet.png`, `viaco-knowledgeHUB.png`, `viaco-journy(1).png`. These are **visual designs**, not proof of working functionality. Names, dates, scores and fictional organization history within images are examples.
6. Current conversation: user now requires feature-by-feature implementation with **Management first**, **Journey later**, and **very granular technical Journey**.

## Goals
- Turn an existing prototype into a pilot-ready VIACO through evidence-based code audit and small independently verifiable tasks.
- Build **Management → Knowledge Hub/Capture → Knowledge/Connector foundation → Journey (and deep technical track) → mobile industrial pilot → deployment qualification**, with foundational security and data services ahead of dependent screens.
- Never infer that a Journey learner is an administrator. Reading lessons, submitting experience, reviewing submissions, assigning learning, and publishing knowledge are separate capabilities.

## How to read and operate this pack
- `01_DOMAIN_AND_ARCHITECTURE.md`: product vocabulary, domain boundaries and cross-cutting guarantees.
- `02_PERMISSION_MATRIX.md`: roles, capabilities, scope and negative authorization cases.
- `03_EXECUTION_WORKFLOW.md`: audit-first gates, task lifecycle, acceptance and evidence.
- `04_BACKLOG_MANAGEMENT.md`: first feature delivery broken into small tasks.
- `05_BACKLOG_KNOWLEDGE.md`: onboarding seed, GitHub+Jira, chat/voice and approvals.
- `06_BACKLOG_JOURNEY.md`: Journey engine and nested technical learning track.
- `07_BACKLOG_DEPLOYMENT_MOBILE.md`: initial deployment and industrial mobile tasks; `17_BACKLOG_DEPLOYMENT_AND_MOBILE_EXTENDED.md`: additional depth.
- `24_PRE_AUDIT_CHECKLIST.md`: exact audit checklist when access is supplied; `08_CODEX_PROMPTS.md`: original prompt set.
- `09_OPEN_DECISIONS.md`: assumptions/decisions requiring resolution from repository and client evidence.

## Hard boundaries
- **No repository audit has been performed.** Every task begins `proposed`; none is `implemented`.
- No code modification or migration until the user's repository is available and the initial audit is recorded.
- Acceptance gates require actual tests/screenshots/logs from a running implementation; planning docs and static mockups do not count.
- Do not use a fixed feature count in technical Journey: 7 **top-level** chapters can contain hundreds of versioned, individually progress-tracked lessons.

## Minimal task format
`ID · Title · Purpose · Dependencies · Scope/authorization · Steps · Acceptance evidence · Status`
Allowed status: `proposed | needs-audit | ready | in-progress | blocked | verified | deferred`.

## Planned rollout
- **R0:** Repository audit + security/data inventory + baseline builds/tests; reconciliation report.
- **R1:** Identity, org/team/user foundation and **Management Hub vertical slices**.
- **R2:** Organizational seed + authoring/capture/approval + knowledge retrieval foundation.
- **R3:** Journey engine + personalized technical tracks + contextual assistant + management progress.
- **R4:** Industrial mobile pilot and on-prem qualification (conditional on customer needs).
Each release should be shippable/testable rather than waiting for the entire product.

## v1.0 extension
Read files `11`–`17` for additional granular tasks, `18` for traceability, `19` for task contract/gates, `20` for Codex prompts, and `21` for pilot release gates. This is a comprehensive **pre-audit planning baseline**, not proven functionality.

## Token-efficient v1.1 usage
The root `AGENTS.md` is the execution authority. The first run uses `CURRENT_TASK.md` and `24_PRE_AUDIT_CHECKLIST.md`; later runs select one task and read the matching backlog section only. See `22_LOCAL_MODEL_ROUTING.md`, `23_TOKEN_EFFICIENCY.md`, and `25_WORKFLOW_PACKAGE_USAGE.md`. Reference blueprint files are **not packaged** and must be provided separately if required.
