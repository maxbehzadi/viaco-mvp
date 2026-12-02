# CURRENT TASK — select exactly one before each coding run

- **Task ID:** AUDIT-01
- **Mode:** READ_ONLY
- **Goal:** Inventory and assess actual VIACO repo against the pre-audit plan.
- **Relevant workflow:** `20_CODEX_PROMPT_LIBRARY.md` → AUDIT-01
- **Required evidence:** real source file paths/line numbers, build/test commands and outcomes, missing/partial/working classifications.
- **Allowed writes:** `docs/viaco/audit/*` and task status only (when these directories are available and safe).
- **Forbidden:** application source edits, dependency installs/upgrades, database migrations, deployment and secret exposure.
- **Stop condition:** completed read-only audit report and recommended first implementation task.

For subsequent tasks replace this template with the single selected ID, explicit in/out scope, dependency IDs, code paths discovered in audit, acceptance criteria, test commands, and one stop condition. Do not proceed to the next task automatically.
