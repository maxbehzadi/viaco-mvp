# 08 — Copy/paste prompts for Codex

## Prompt A — Initial repository audit (FIRST prompt after access)

```text
You are the lead engineer/auditor for VIACO. Read AGENTS.md and every file in docs/viaco/workflows (or the provided VIACO_Planning_Workflows directory), plus four referenced VIACO blueprints and actual UI mockups if present, BEFORE changing code. The repository is a small experimental prototype, not proof of correct architecture.

TASK: READ-ONLY AUDIT. Do not edit implementation, run migrations, delete files, install untrusted scripts, or use production secrets. Inspect actual repository structure and relevant source in depth. Identify stack, build/run commands, security/auth, tenant model, database, migrations, frontend routing, API, AI/RAG, connectors, background workers, deployment, tests, CI and issues. If safe, run read-only build/lint/test commands on non-production development environment; explain side effects before unsafe commands.

Map observed implementation to feature IDs in workflow files: Management, Knowledge Core, Org Seed, Capture, Git/Jira ingestion, Journey, AI assistant, Mobile and On-Prem. For EVERY conclusion provide file:line evidence, status (working/partial/broken/missing/unverified), severity, confidence, recommendation (keep/refactor/replace), dependency and risk. Pay particular attention to Journey learner vs manager permissions; contributor vs reviewer/publisher permissions; source ACL and cross-tenant security; draft vs approved knowledge; code citation accuracy; 100+ technical steps; deployment mode separation.

Deliver docs/viaco/audit/REPO_INVENTORY.md, FINDINGS.md, GAP_MATRIX.md, RISKS.md, DECISION_LOG.md and a proposed revised TASK_ORDER.md. Do not claim code is working unless proven by execution/tests. Stop after audit and ask for approval to implement the first slice.
```

## Prompt B — Reconcile plans after audit

```text
Read the latest VIACO audit, all workflow files and product blueprints. Do not rewrite requirements based only on what the prototype happened to implement. For each task ID, record code paths, current state (working/partial/broken/missing), dependencies, test impact, security issues and estimate size (XS/S/M/L). Split every M/L task into independent XS/S vertical slices with demonstrable acceptance criteria. Identify duplicate implementations and consolidate shared infrastructure. Prioritize security/tenant foundations and Management Hub first, then Knowledge Hub, knowledge ingestion/approval and Journey, then mobile and deployment qualification as dependencies permit. Produce TASK_ORDER.md and TASK_STATUS.md; no code changes yet.
```

## Prompt C — Execute exactly ONE task

```text
You are implementing VIACO task <TASK-ID> from TASK_ORDER.md. Read AGENTS.md, workflow requirements, role matrix and current status. Before editing, summarize task goal, current implementation evidence, affected files, security boundary, acceptance criteria, test cases and rollback/migration risk. Work on ONLY this task and the smallest necessary prerequisite fix. Avoid unrelated refactors, invented APIs and wholesale rewrites.

Implement with tests including at least one negative authorization or failure-path case where relevant. Run targeted test/lint/typecheck/build, report exact commands and observed results. Update TASK_STATUS.md and DECISION_LOG.md with changed paths and proof. Include diff summary, remaining risks, and the next recommended task. Do not start the next task without a separate instruction. If spec and implementation conflict, record the conflict and stop before irreversible changes.
```

## Prompt D — Management Hub first slice

```text
Begin with Management Hub in 04_BACKLOG_MANAGEMENT.md, but first verify ID/tenant security and minimal organization/Journey contracts it depends on. Execute the smallest unblocked MGT task in TASK_ORDER.md, no more than one task per turn. Journey learner must not gain management read/write by being assigned a Journey. Keep KPI definitions grounded in progress events and authorized employee scopes. Match the management mockup only after server behavior is verified. Record acceptance proof and stop.
```

## Prompt E — Deep technical Journey slice

```text
Work on the next unblocked JRN/TEC task in 06_BACKLOG_JOURNEY.md. Treat seven major navigation phases as groups; technical learning must scale to hundreds of nested steps without hardcoding or duplicating UI logic. Define prerequisites, version pinning, code snippets with exact repo/SHA/line citations, error/incident history, evaluations and mentor sign-offs. Learner sees only their authorized path and does not inherit Management, Capture or publishing permissions. Assistant must use only authorized approved sources and must never invent historical causes. Complete one small task with tests; update task ledger and stop.
```

## Prompt F — Quality/security verification before pilot

```text
Perform a read-only release gate review across the completed VIACO MVP tasks. Verify tenant isolation and resource ACL; Journey vs Management access; capture draft vs approval; reviewer separation; citations and code versions; deletion/retention; offline conflict behavior where applicable; local-only AI egress controls; restore rehearsal evidence; audit logging. Run documented non-destructive tests and report pass/fail/unverified. Produce a go/no-go checklist with blockers and file:line evidence. Do not deploy or mutate production.
```

## Response format for EVERY Codex task
1. Task ID and scope
2. Current code evidence
3. Changes made (or audit-only)
4. Tests: exact command / result
5. Security and backward compatibility
6. Updated workflow/task files
7. Blockers, uncertainties, next single task

> v1.0: use more specific prompts in `20_CODEX_PROMPT_LIBRARY.md` when possible.
