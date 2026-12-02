# 21 — Pilot readiness scorecard (evidence-based, no invented scores)

| Gate | Minimum acceptance | Owner | Evidence |
|---|---|---|---|
| G0 Repository audited | Baseline findings and keep/refactor decisions, no undocumented code status | Engineering | AUDIT-01 output |
| G1 Identity | Tenant source resolved from auth; denied access tests for every role | Security | IAM/SEC/TST tests |
| G2 Management | Scoped employee list/details, assignment, real progress projection, audit | Product/QA | MGT/MGE E2E |
| G3 Knowledge | Org seed + published version; contributor submits, reviewer publishes | Knowledge owner | ORG/CAP/GOV E2E |
| G4 Technical evidence | Source version and ACL, exact citation, update and deletion tested | Engineering | ING/KN/INT |
| G5 Journey | 7 top-level chapters, 250 nested technical activities, version pinning, assessments | Product/QA | JRN/JDX/TEC performance/E2E |
| G6 Assistant | Current vs historical, exact code and citation, negative unauthorized retrieval | AI/Security | AST/AIR evaluations |
| G7 Deployment | clean install, network policy, upgrade/restore and operator checklist | DevOps/customer IT | DEP/DPE/OPS |
| G8 Industrial (conditional) | offline drafts, safe runbook, device revoke and sync conflict UAT | Factory/customer | MOB/MEX |
| G9 Privacy | retention, purge, data flows, audit and role restrictions accepted | Privacy/security | SEC/OPS |

No numerical quality score without measurements. Every gate status is `PASS`, `FAIL`, `BLOCKED`, or `NOT TESTED` with evidence. Deployment is a separate explicit action, not implied by passing the gate. Define scope of pilot (software vs industrial) before declaring readiness.
