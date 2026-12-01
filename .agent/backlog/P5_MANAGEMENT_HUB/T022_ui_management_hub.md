# TASK T022: Ui Management Hub
- **Phase:** P5_MANAGEMENT_HUB
- **Skills:** skill-tdd-angular.md,skill-status-sync.md
- **Goal:** Build Angular 'Onboarding Hub' ('Mitarbeiter im Onboarding') table, KPI strip, right-hand employee detail + 7-step checklist + qualitative indicators, and E2E/unit tests.

## Mandatory TDD Steps
1. **Red:** Write failing unit, integration, and security/ACL tests BEFORE writing production code. Confirm test runner fails for the expected reason.
2. **Green:** Implement the smallest clean change across Domain, Application, Infrastructure/API, or Angular UI to satisfy all acceptance criteria.
3. **Refactor:** Remove duplication, verify strict `TenantId` scoping, check token/prompt hygiene, and re-run full test suite.

## Acceptance Criteria
- All new and existing tests pass with zero skipped security or cross-tenant isolation tests.
- No unverified mock data is persisted as canonical truth; all mutations respect immutability and outbox rules.
- `.agent/STATUS.md` is updated to mark `T022` complete and advance `CURRENT_TASK_ID`.
