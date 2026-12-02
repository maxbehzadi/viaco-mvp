# 19 — Execution gates, backlog granularity and task contract

## Stage 0: evidence & audit (no code edits)
- A0. Identify source blueprints and actual mockups; record unavailable material.
- A1. Inventory source files, frameworks, routes, pages, endpoints, DB, auth, workers, connectors, models, tests, Docker and infrastructure.
- A2. Build/test in isolated environment only when commands are safe and user authorized.
- A3. Record per-task status `existing-working` / `existing-broken` / `partial` / `missing` / `unknown`; evidence `path:line` and test output.
- A4. Reconcile overlap, architecture divergence and open decisions; produce `TASK_ORDER.md` and first approved vertical slice.

## Stage 1: nonnegotiable foundations (enables first Management slice)
- P0 identity, tenant isolation, capability + resource policy, org/team and Journey assignment/progress contracts, test harness. Only the minimal foundation for the selected task is implemented.

## Stage 2: Management Hub first (user preference)
- M0 read-only manager scoped list/detail; M1 invitations and team membership; M2 assignment, mentor, path; M3 progress, KPIs, status; M4 authoring/exports. Never fabricate progress; can temporarily seed test fixtures.

## Stage 3: Knowledge lifecycle
- K0 company initial import, effective-dated org relations; K1 knowledge core, source/version/provenance; K2 manual text capture → author confirmation → reviewer publish; K3 voice/STT; K4 GitHub backfill + delta; K5 second connector; K6 policy-filtered index and citations. Order may be changed based on audited existing code and blockers.

## Stage 4: Journey & assistant
- J0 path authoring and versions; J1 learner seven-phase shell; J2 deep technical content, 250-step fixture; J3 progress and assessments; J4 contextual assistant; J5 quality/evals. A manager can assign Journey before full learner UI only if assignment semantics and permission tests are complete.

## Stage 5: pilot mode qualification
- D0 deployment profiles, local-only data; D1 restore and upgrade; D2 industrial mobile only when industrial pilot; D3 full security + UAT gates.

## Small task contract (copy for EVERY task)
```yaml
task_id: MGT-06
status: not_audited  # audited | ready | in_progress | blocked | verified
purpose: ""
user_story: "As a [role], I can [action], so that [outcome]."
allowed_actor_and_resource_scope: ""
preconditions: []
dependencies: []
source_references: []
observed_code_evidence: []
api_contract: {request: null, response: null, errors: []}
data_changes: []
ui_states: [loading, empty, ready, denied, error]
side_effects: []
audit_events: []
negative_tests: []
normal_tests: []
nonfunctional_requirements: []
acceptance_criteria: []
rollback_plan: ""
out_of_scope: []
test_commands: []
proof: []
```
Tasks >1 working day / multiple independent concepts are split before coding, with child IDs `MGT-06a`, `MGT-06b`. Preserve parent as tracking-only after split. Avoid adding implementation of another module as implicit side effect. A tiny prerequisite bug fix must be documented.

## Definition of Ready
Actual repo evidence, dependencies resolved, permissions+failure cases, acceptance tests, migration approach, estimated scope and data protection impact specified; no unresolved blocking product decision.

## Definition of Done
Tests + negative ACL pass, code reviewed, migrations + rollback documented, audit/observability in place, docs/task ledger updated, no speculative claims, changes scoped to task, stop after one task. Final pilot signoff additionally requires UAT, backup restore, egress verification, dependency/security review and operator handover.

## Status meanings
`not_audited`: repository unavailable; `audited`: observed; `ready`: specified/unblocked; `in_progress`: one task under execution; `blocked`: decision/dependency missing; `verified`: requirements and tested code evidence present. Never mark verified only because code exists.
