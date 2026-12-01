---
description: Execute the single active task in .agent/STATUS.md using strict TDD and update state
---
1. Read `.agent/STATUS.md` and identify `CURRENT_TASK_ID` and `CURRENT_TASK_FILE`.
2. Read ONLY `CURRENT_TASK_FILE` and the exact skill files listed under `Skills:`. Do not read unrelated backlog files.
3. Enforce all non-negotiable guardrails in `GEMINI.md` and `.agent/ARCHITECTURE_AND_DOMAIN.md` (strict tenant isolation, no unapproved indexing, anti-prompt-injection, Web MVP scope only).
4. Execute TDD:
   - Write failing tests first (`Red`).
   - Implement code (`Green`).
   - Refactor and run all relevant tests (`Refactor`).
5. Follow `.agent/skills/skill-status-sync.md` to update `.agent/STATUS.md` and prepare a concise completion report.
