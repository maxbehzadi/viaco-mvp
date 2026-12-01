# TASK T001: Repo Docker Setup
- **Phase:** P0_FOUNDATION
- **Skills:** skill-tdd-dotnet.md,skill-status-sync.md
- **Goal:** Scaffold .NET 9 Modular Monolith solution, Angular 19+ web skeleton, and Docker Compose (PostgreSQL 16, Qdrant, MinIO) with health checks.

## Mandatory TDD Steps
1. **Red:** Write failing unit, integration, and security/ACL tests BEFORE writing production code. Confirm test runner fails for the expected reason.
2. **Green:** Implement the smallest clean change across Domain, Application, Infrastructure/API, or Angular UI to satisfy all acceptance criteria.
3. **Refactor:** Remove duplication, verify strict `TenantId` scoping, check token/prompt hygiene, and re-run full test suite.

## Acceptance Criteria
- All new and existing tests pass with zero skipped security or cross-tenant isolation tests.
- No unverified mock data is persisted as canonical truth; all mutations respect immutability and outbox rules.
- `.agent/STATUS.md` is updated to mark `T001` complete and advance `CURRENT_TASK_ID`.
