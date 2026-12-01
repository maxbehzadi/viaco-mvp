# TASK T005: Org Import Staging Diff Api
- **Phase:** P1_ORG_SEED
- **Skills:** skill-tdd-dotnet.md,skill-status-sync.md
- **Goal:** Implement POST /api/v1/org/imports and GET /api/v1/org/imports/{id}/diff matching strictly on tenant_id + external_key without auto-merging by name.

## Mandatory TDD Steps
1. **Red:** Write failing unit, integration, and security/ACL tests BEFORE writing production code. Confirm test runner fails for the expected reason.
2. **Green:** Implement the smallest clean change across Domain, Application, Infrastructure/API, or Angular UI to satisfy all acceptance criteria.
3. **Refactor:** Remove duplication, verify strict `TenantId` scoping, check token/prompt hygiene, and re-run full test suite.

## Acceptance Criteria
- All new and existing tests pass with zero skipped security or cross-tenant isolation tests.
- No unverified mock data is persisted as canonical truth; all mutations respect immutability and outbox rules.
- `.agent/STATUS.md` is updated to mark `T005` complete and advance `CURRENT_TASK_ID`.
