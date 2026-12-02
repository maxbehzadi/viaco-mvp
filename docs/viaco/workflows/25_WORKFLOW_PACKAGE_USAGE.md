# 25 — How to use this pack in a VIACO repository

1. Extract at **repository root**; this yields root `AGENTS.md` and `docs/viaco/workflows/*.md`.
2. **If a root `AGENTS.md` already exists, merge it manually; do not overwrite existing team instructions.**
3. This ZIP intentionally contains **workflow source files only**. The four reference technical blueprint documents and three UI images from the conversation are **not embedded**; copy them to an agreed `docs/viaco/references/` path if Codex must inspect them. Until then mark those external references unavailable rather than pretending they were read.
4. Confirm any live implementation assumptions with repository audit (AUDIT-01). Do not use prior documentation as proof of implemented features.
5. Manage one task through `CURRENT_TASK.md`, `TASK_STATUS.md`, and the selected backlog; do not ask Codex to read all docs every session.
6. Use CLI provider profile to choose LOCAL or CLOUD session; the workflow file cannot autonomously route models.
7. The source root `AGENTS.md` is the mandatory policy; files in `docs/viaco/workflows` contain detailed task planning.
