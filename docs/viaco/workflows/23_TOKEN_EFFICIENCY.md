# 23 — Token-efficient Codex task protocol

1. Read root `AGENTS.md` once at task start and `CURRENT_TASK.md` for exact ID/scope. Do not consume every backlog.
2. Open `TASK_INDEX.md` only to locate ID; then the **single** relevant backlog section and necessary permission policy. Architecture decisions only if material.
3. Inspect existing symbols with `rg --files`, `rg -n` and short targeted reads, excluding build outputs, dependencies and generated data.
4. Before edit: state task ID, impacted files, one acceptance test, and risk. Existing plan/ADR is reused unless evidence conflicts.
5. Implement a minimal vertical slice; do not broaden to adjacent tasks or rewrite established frameworks.
6. Run focused tests and relevant negative security tests. Do not repeat unchanged failures.
7. Write a short evidence-based result and task ledger entry. If blocked by unresolved ambiguity, record and stop.
8. Initial repository audit and major architecture decisions justify broader context, but still read in bounded batches.

**Do not optimize away tests or permission checks.** Token savings are secondary to correctness and security.
