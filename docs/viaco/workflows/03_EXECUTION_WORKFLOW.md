# 03 — Development workflow, release gates, task standards

## Workflow 0: understand before coding
`Existing documents/mockups → repository provided → inventory → run/tests → architecture/security/data audit → gap matrix → keep/refactor/replace → prioritized tasks → implementation`.

### Gate A — Source review (complete at planning level)
- Four documents and three mockups reviewed. All details are proposed target architecture, not observed implementation.
- Ambiguities and unresolved assumptions recorded in `09_OPEN_DECISIONS.md`.

### Gate B — Repo inspection (NOT STARTED)
- Get read-only access or local archive. Inventory languages, runtime versions, frontend, backend, routing, auth, schema, migrations, queues, workers, AI calls, tests, CI/CD and secrets.
- Run build/tests/lint against documented environment where safe. Do not use production credentials or alter production data.
- Capture file:line evidence for each finding; distinguish broken functionality from stylistic debt.
- Map working screens, endpoints and DB to feature IDs. Record keep/refactor/replace recommendation with cost/risk.

### Gate C — Plan reconciliation (NOT STARTED)
- Update each task as `existing-working / existing-broken / missing / unknown` with code pointers.
- Confirm target stack against actual stack (never enforce .NET/Angular just because a document proposed it).
- Freeze first vertical slice and precise acceptance tests; identify necessary migrations and rollback strategy.

### Gate D — One small feature at a time
1. Select next unblocked task; write purpose, security scope and acceptance examples.
2. Introduce/update automated test first where meaningful; implement minimal server behavior.
3. Add database migration + tenant indexes and authorization; verify backwards compatibility.
4. Add UI and accessible states: loading, empty, error, permissions, success.
5. Run unit/integration/contract/E2E/security tests and capture evidence.
6. Review code and performance, record findings, mark verified only when criteria pass.
7. Release behind feature flag as appropriate; update documentation and next task.

## Definition of Ready
- User story; permitted actor; dependencies; affected services/data; exact API/UI behavior; validation errors; observability; acceptance test; rollback/feature flag.

## Definition of Done
- Authorized functionality tested (including cross-tenant negatives); idempotency where needed; migration reversible/repairable; audit event; clear UX states; monitoring; docs and changelog updated; no leaked secrets; regression suite green.

## Recommended increments
- M1: Auth + org/team membership + management list of scoped onboarding assignments (read only).
- M2: Add/invite employee + assign versioned path + mentor + status/progress.
- M3: Initial org knowledge seed + review and publication.
- M4: Text capture → proposal → review → publish → search.
- M5: Voice capture + transcription + consent/privacy + review.
- M6: Connectors backfill + evidence + feature mapping + delta sync.
- M7: Learner Journey 7 chapters + modular technical curriculum + contextual AI.
- M8: Mobile industrial pack + deployment qualification, based on pilot customer needs.

## Evidence ledger template
| ID | Repo evidence file:line | Current status | Decision keep/refactor/replace | Test result | Owner | Next action |
|---|---|---|---|---|---|---|
| MGT-01 | TBD | not audited | TBD | TBD | TBD | inspect code |

## Anti-patterns to avoid
- Building a beautiful management mock without real permissions and progress data.
- Hard-coding 7 lessons when 7 are top-level Journey stages.
- Re-embedding on every query; storing only vector copies of company history.
- Automatically publishing AI summaries or changing previously completed courses.
- Rewriting the whole codebase before knowing what works.

## v1.0 operating loop
`Requirements → audit → file:line gap matrix → dedupe ownership → task split → one unblocked XS/S task → auth/failure test → minimal code → tests → evidence → ledger → STOP`. See `19_PHASE_GATES_AND_TASK_SPEC.md`.
