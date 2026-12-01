---
description: Audit repository state, security guardrails, and STATUS.md consistency before continuing
---
1. Read `.agent/STATUS.md`, `GEMINI.md`, and `.agent/ARCHITECTURE_AND_DOMAIN.md`.
2. Verify `CURRENT_TASK_ID` points to an existing file in `.agent/backlog/` and matches completed tasks.
3. Check for any cross-tenant query bypasses, unapproved vector indexing paths, or scope creep (e.g., Flutter mobile or unapproved HR scoring).
4. Report any discrepancies and fix `.agent/STATUS.md` if out of sync.
