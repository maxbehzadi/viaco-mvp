# TASK T020: Management Kpi Read Models
- **Phase:** P5_MANAGEMENT_HUB
- **Skills:** skill-tdd-dotnet.md,skill-status-sync.md
- **Goal:** Build event-driven management read models and GET /api/v1/management/metrics derived strictly from append-only progress_events within manager scope.

## Mandatory TDD Steps
1. **Red:** Write failing unit, integration, and security/ACL tests BEFORE writing production code. Confirm test runner fails for the expected reason.
2. **Green:** Implement the smallest clean change across Domain, Application, Infrastructure/API, or Angular UI to satisfy all acceptance criteria.
3. **Refactor:** Remove duplication, verify strict `TenantId` scoping, check token/prompt hygiene, and re-run full test suite.

## Acceptance Criteria
- All new and existing tests pass with zero skipped security or cross-tenant isolation tests.
- No unverified mock data is persisted as canonical truth; all mutations respect immutability and outbox rules.
- `.agent/STATUS.md` is updated to mark `T020` complete and advance `CURRENT_TASK_ID`.
