# TASK T011: Ui Knowledge Hub Capture
- **Phase:** P2_KNOWLEDGE_HUB
- **Skills:** skill-tdd-angular.md,skill-status-sync.md
- **Goal:** Build Angular Wissenshub ('Erfahrung erfassen') UI with text/voice modes, transcript editor, right-panel 'Erkannte Erkenntnis bestätigen' card, and TDD unit tests.

## Mandatory TDD Steps
1. **Red:** Write failing unit, integration, and security/ACL tests BEFORE writing production code. Confirm test runner fails for the expected reason.
2. **Green:** Implement the smallest clean change across Domain, Application, Infrastructure/API, or Angular UI to satisfy all acceptance criteria.
3. **Refactor:** Remove duplication, verify strict `TenantId` scoping, check token/prompt hygiene, and re-run full test suite.

## Acceptance Criteria
- All new and existing tests pass with zero skipped security or cross-tenant isolation tests.
- No unverified mock data is persisted as canonical truth; all mutations respect immutability and outbox rules.
- `.agent/STATUS.md` is updated to mark `T011` complete and advance `CURRENT_TASK_ID`.
