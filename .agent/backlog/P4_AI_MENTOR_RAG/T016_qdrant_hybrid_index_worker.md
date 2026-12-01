# TASK T016: Qdrant Hybrid Index Worker
- **Phase:** P4_AI_MENTOR_RAG
- **Skills:** skill-tdd-dotnet.md,skill-rag-security.md,skill-status-sync.md
- **Goal:** Consume KnowledgeRevisionPublished & SourceDeleted outbox events to maintain Qdrant hybrid index (dense + sparse/BM25) with deterministic point IDs and retry/DLQ.

## Mandatory TDD Steps
1. **Red:** Write failing unit, integration, and security/ACL tests BEFORE writing production code. Confirm test runner fails for the expected reason.
2. **Green:** Implement the smallest clean change across Domain, Application, Infrastructure/API, or Angular UI to satisfy all acceptance criteria.
3. **Refactor:** Remove duplication, verify strict `TenantId` scoping, check token/prompt hygiene, and re-run full test suite.

## Acceptance Criteria
- All new and existing tests pass with zero skipped security or cross-tenant isolation tests.
- No unverified mock data is persisted as canonical truth; all mutations respect immutability and outbox rules.
- `.agent/STATUS.md` is updated to mark `T016` complete and advance `CURRENT_TASK_ID`.
