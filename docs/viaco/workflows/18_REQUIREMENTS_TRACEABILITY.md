# 18 — Requirements traceability and coverage audit

## Authority hierarchy
1. Explicit current user product decisions and actual authorized customer requirements.
2. Four VIACO blueprint documents (historical target design; proposals, not observed code).
3. Three UI screenshots as UX references, NOT source of business logic or real employee data.
4. Workflow pack IDs and decisions register.
5. Actual repository evidence for implementation status only; existing code does not overrule product requirements.

## Source documents to locate (copy into `docs/viaco/references/` if permissions allow)
- `VIACO_Knowledge_Extraction_Implementation_Guide_FA` — GitHub/Jira, source versions, historical data, citations, RAG, ACL, sync.
- `VIACO_Journey_Organizational_Knowledge_Technical_Blueprint_FA` — company seed, daily report voice/chat, review, Journey, mentor.
- `VIACO_Deployment_OnPrem_Playbook_FA` — deployment modes, on-prem runtime, secrets, restore, customer operations.
- `VIACO_MVP_Modules_System_Architecture_FA` — Management, Knowledge Hub, Journey, Mobile, data, services, pilot.
- `viaco-managemnet.png`, `viaco-knowledgeHUB.png`, `viaco-journy(1).png` — UX mockups.

## Requirement → implementation trace map
| Requirement | Primary task sets | Evidence required |
|---|---|---|
| First-time company history, people, management, partners, products | ORG, GOV, PLT | Seed API, revisions, test |
| Source code and ticket backfill, PR/bug lifecycle | ING, INT, KN | Connector contract, checksum, citations |
| Chat/voice report and human-reviewed publication | CAP, GOV, KN | State machine, permission and STT tests |
| Management scoped employees, journey assignments, progress | MGT, MGE, IAM | API + UI + permissions + projection |
| Seven-phase Journey with 100+ technical substeps | JRN, TEC, JDX | 250-node fixture, E2E and API contract |
| Right-side assistant, exact historic code and bug reasoning | AST, AIR, TEC | Retrieval eval, exact SHA/line and ACL |
| Software and industrial curricula | JDX, MOB, MEX | Customer role/asset flows |
| SaaS, dedicated, on-prem, local model | DEP, DPE, OPS | Install matrix, no-egress, restore |
| Security, data rights, QA and deployment acceptance | IAM, SEC, TST, QA, OPS | Policy suite + signoff |
| Audit existing prototype before editing | PLT, 03, 08 | file:line report and task reconciliation |

## Mandatory coverage audit
Before labeling workflows implementation-ready, ensure every requirement has a unique owner task, all dependencies are resolved, no feature has duplicate persistence models, every writable workflow has a negative authorization test, and every user-facing UI path has backend/API/storage and failure-path requirements.

## Important gaps not resolvable without repository/customer
Actual stack, actual code status, identity provider, customer security requirements, target AI models, pilot customer industry, legal retention, production sizing, existing deployments and true supported languages. Record as decisions; do not fabricate answers.
