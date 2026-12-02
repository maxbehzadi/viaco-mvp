# 09 — Unresolved decisions and assumptions register

| ID | Question | Proposed default until verified | Owner / trigger |
|---|---|---|---|
| DEC-01 | What stack actually exists? | Audit before preserving/replacing; blueprint .NET/Angular is NOT binding | Repo audit |
| DEC-02 | Does Journey learner get Capture access? | No, unless separately granted `knowledge.create_draft` | Product/customer permission review |
| DEC-03 | Can a contributor approve own report? | No automatic publication; author confirmation and reviewer separation by policy | Security/customer |
| DEC-04 | Who can see Management? | Scoped onboarding manager and permitted mentor; not learner | Tenant admin |
| DEC-05 | Does '7-step Journey' mean exactly seven steps? | Seven UX phases only; unlimited nested lessons | UI/content review |
| DEC-06 | Are technical Knowledge Cards editable by learners? | No; can flag a gap/request correction | Product |
| DEC-07 | Can an AI generated Journey lesson be auto-published? | No, human approval and source citation required | Knowledge owner |
| DEC-08 | Is on-prem air-gapped required in first pilot? | No; local-only/no-egress option designed, fully air-gapped qualified separately | Pilot customer |
| DEC-09 | Is mobile compulsory for software pilot? | No; compulsory scope only if industrial pilot contracted | Pilot segmentation |
| DEC-10 | Which STT/LLM/embedding provider is compliant? | Pluggable gateway; no raw sensitive data leave boundary without permission | Customer IT/DPA |
| DEC-11 | What is identity source? | OIDC/SSO where possible, tenant isolation server-side | Repo + customer IT |
| DEC-12 | Which product features need 100+ technical steps? | Data-driven curriculum templates; per-team pilot scope | Pilot team |
| DEC-13 | Should historical imported knowledge publish automatically? | Evidence ingestion separate from verified claims; decision/RCA gated | Knowledge reviewer |
| DEC-14 | How to handle changed org chart/company seed? | Effective dated immutable revisions and superseded version | Organization admin |
| DEC-15 | What does Management KPI 'performance' mean? | Exclude unsupported motivational/behavior scores from MVP | Product/legal |
| DEC-16 | Does learner assistant see unpublished report? | No by default, except own draft in explicitly designed workflow | Security |
| DEC-17 | What is retention/deletion policy? | Tenant-specific policy + backups/index purge procedures | Customer legal/IT |
| DEC-18 | Can mentor access all private code from team? | Only source resource authorization grants, not title alone | Source owner |

## Working assumptions
- The four VIACO documents are design proposals, not evidence that code exists.
- All screenshot organization/person/date values are demonstration-only.
- No source repository, runtime logs, database dump or actual code has been inspected.
- Work proceeds in task increments; no broad refactor without evidence and acceptance.

## v1.0 additional decisions before production
| DEC-19 | What is actual pilot vertical and device/field constraints? | Verify software vs industrial with customer | Product/customer |
| DEC-20 | Who authors and publishes Journey curriculum distinct from knowledge reviewers? | Explicit curriculum author/publisher capabilities | Product/customer |
| DEC-21 | How does safety-critical industrial content get emergency recall? | Review + blocking recall, no AI-generated unsafe instructions | Safety/customer |
| DEC-22 | What is tenant-specific language, localization and accessibility scope? | German/English UI baseline; verify customer requirements | Product/customer |
| DEC-23 | What is evidence retention and employee privacy policy for progress analytics? | Minimal necessary metrics, legal review | Customer legal |
| DEC-24 | What is minimum validated AI eval threshold? | Establish from pilot evaluation corpus before acceptance | AI/QA |
| DEC-25 | What is on-prem support boundary, patch cadence and offline update support? | Document service contract before promise | DevOps/customer IT |
| DEC-26 | Should a knowledge creator also be a Journey learner? | Independent grants permitted, never implied by learner status | Product/tenant admin |
| DEC-27 | Which content lifecycle actions trigger Journey lesson reapproval? | Versioned impact analysis, no silent course replacement | Product/knowledge owner |
