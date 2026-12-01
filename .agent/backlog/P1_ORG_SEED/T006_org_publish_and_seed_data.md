# TASK T006: Org Publish And Seed Data
- **Phase:** P1_ORG_SEED
- **Skills:** skill-tdd-dotnet.md,skill-status-sync.md
- **Goal:** Implement POST /api/v1/org/imports/{id}/publish emitting OrgSeedPublished and load realistic VIACO demo seed data (no unverified mock dates treated as fact).

## Mandatory TDD Steps
1. **Red:** Write failing unit, integration, and security/ACL tests BEFORE writing production code. Confirm test runner fails for the expected reason.
2. **Green:** Implement the smallest clean change across Domain, Application, Infrastructure/API, or Angular UI to satisfy all acceptance criteria.
3. **Refactor:** Remove duplication, verify strict `TenantId` scoping, check token/prompt hygiene, and re-run full test suite.

## Acceptance Criteria
- All new and existing tests pass with zero skipped security or cross-tenant isolation tests.
- No unverified mock data is persisted as canonical truth; all mutations respect immutability and outbox rules.
- `.agent/STATUS.md` is updated to mark `T006` complete and advance `CURRENT_TASK_ID`.
