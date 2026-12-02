# 20 — Codex prompts for a controlled task-by-task workflow

## Task-specific preface (include in Codex requests)
```text
Follow root AGENTS.md. Read CURRENT_TASK.md, the single relevant backlog section, and only the permission/architecture sections that directly affect the assigned task. For AUDIT-01, use 24_PRE_AUDIT_CHECKLIST.md and inspect relevant repository structure selectively. Treat reference blueprints and UI screenshots as design references only if actually available. Cite observed code file:line; never infer implementation. One task, verify, update ledger, stop.
```

## 1 — READ-ONLY repository audit
```text
TASK AUDIT-01. Read repo only. Identify real stack, services, UI screens, auth, tenant scoping, DB/migrations, AI, ingestion, workers, tests, security, CI and deploy artifacts. For every applicable workflow ID classify working/partial/broken/missing/unknown, link exact code evidence and safe test result. Create docs/viaco/audit/{REPO_INVENTORY,FINDINGS,GAP_MATRIX,SECURITY_THREATS,DECISION_LOG,TASK_ORDER}.md. No app code edits, dependency upgrades or production access. Stop.
```

## 2 — TASK SPLITTING, no code changes
```text
TASK PLAN-01. Use audit findings. For each task larger than one vertical behavior split into child IDs with one API/data/UI/testing outcome, explicit dependencies and one acceptance test. Detect duplicate implementations across screens, retrieval, user and identity stores. Prioritize prerequisites + first Management read-only page. Write TASK_ORDER.md and TASK_STATUS.md; do not write app code. Stop.
```

## 3 — PERMISSION CONTRACT (before Management)
```text
TASK <IAM-ID>. Identify real auth. Implement just the selected permission rule/contract with table-driven positive and negative policy tests for learner, contributor, reviewer, mentor, manager, tenant admin and other tenant. No frontend-only checks. Audit proof and stop.
```

## 4 — MANAGEMENT first task
```text
TASK <MGT-ID or MGE-ID>. Review mockup plus existing route/API; implement one small end-to-end Management behavior only. Filter scoped employees server-side. The learner cannot inherit management access. Include loading/empty/denied/error states and targeted tests. Evidence, ledger, stop.
```

## 5 — INITIAL ORGANIZATION SEED
```text
TASK <ORG-ID or GOV-ID>. Build one piece of first-time company import (history, people, teams, reporting line, products, partners). Preview and validate. Use immutable, effective-dated published revisions and source provenance; never publish draft by accident. Verify cross-tenant policy. Stop.
```

## 6 — CAPTURE CHAT then VOICE
```text
TASK <CAP-ID>. Implement one report transition from draft to extraction to author confirmation to review to published version, based on selected task. Capture permission != review != publish. Voice needs validated file, consent, transcript correction and retention. Tests must cover replay and bypass attempt. Stop.
```

## 7 — SOURCE CONNECTOR and technical evidence
```text
TASK <ING-ID or INT-ID>. Implement one connector behavior or reusable ingestion component, scoped read-only and idempotent. Persist source IDs, ACL, hash and immutable versions. Do not invent root cause. Validate code exact SHA/line. Stop.
```

## 8 — JOURNEY BUILDER or LEARNER
```text
TASK <JRN-ID or JDX-ID or TEC-ID>. Keep seven phases presentation-only and support 100–300 nested technical steps with shared renderer and curriculum version. One lesson behavior per task, server-side scope checks and validated completion policy. No duplicate content store; reuse published knowledge. Stop.
```

## 9 — ASSISTANT/RAG
```text
TASK <AST-ID or AIR-ID>. Implement one scoped retrieval or assistant behavior. Derive tenant/user/assignment from session on server, approved knowledge only, citations to exact version. Test unauthorized retrieval, source revocation and false historical code claims. No privileged tool execution. Stop.
```

## 10 — MOBILE INDUSTRIAL and ON-PREM
```text
TASK <MOB-ID or MEX-ID or DEP-ID or DPE-ID>. Implement one behavior for target pilot only. Safety content must be approved/current. Verify revocation, offline sync conflicts and no unauthorized AI egress. Never deploy into production without separate user authorization. Stop.
```

## 11 — RELEASE REVIEW only
```text
TASK RELEASE-01. Read-only gate. Produce pass/fail/unverified for end-to-end Management, organization seed, capture review, 250-step Journey, assistant sources, tenant isolation, industrial offline if scoped, backup restore, no-egress on-prem, secrets, accessibility, test evidence and customer UAT. A failing critical item means NO-GO. Do not deploy or edit app code. Stop.
```

## Codex response format every run
`Task ID | observed files:lines | plan | exact changed paths | tests commands and results | denied-path test | migrations/rollback | risk/blocked | updated ledger | ONE next task`. Never label a task complete without test evidence.
