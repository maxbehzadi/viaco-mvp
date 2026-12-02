# 02 — Authorization matrix v0.1 (proposal; validate with stakeholders)

Legend: **O** own scope, **T** assigned team scope, **A** tenant admin, **G** explicit resource grant, **—** denied by default. Some combinations require both role + scope.

| Capability | Learner | Contributor | Mentor/Lead | Reviewer | Onboarding Manager | Tenant Admin |
|---|---|---|---|---|---|---|
| View own Journey | O | O if assigned | O if assigned | O if assigned | O if assigned | O if assigned |
| View others' progress | — | — | T assigned mentees | — | T/G | A, subject to policy |
| Assign/change Journey | — | — | G/T | — | T/G | A |
| Manage org/team membership | — | — | — | — | G limited | A |
| View approved technical knowledge | G | G | G | G | G | G |
| Ask assistant about authorized knowledge | G | G | G | G | G | G |
| Create chat/voice knowledge draft | — by default | O/G | G | G | G | G |
| Edit own unpublished report | — by default | O | O/G | O/G | O/G | O/G |
| Confirm extracted own proposal | — by default | O | O/G | O/G | O/G | O/G |
| Review/publish knowledge | — | — | G with separation of duties | G | — by default | A/G with policy |
| Import organizational seed | — | — | — | G for assigned categories | — by default | A |
| Configure Git/Jira connectors | — | — | — | — | — | A/IT integration grant |
| Configure roles/access | — | — | — | — | — | A |
| Export audit/analytics | — | — | limited T/G | limited review G | scoped T/G | A |

**Important:** columns represent separable capability sets, not necessarily mutually exclusive job titles. An employee can hold Learner + Contributor with an explicit permission grant. Being a learner does **not** make a person a contributor; being a contributor does **not** allow publication. A Tenant Admin role should not automatically override highly confidential resource ACLs without an explicit organizational policy.

## Authorization evaluation
1. Verify signed identity/session and tenant membership.
2. Check explicit `permission` (e.g. `journey.assignment.read`, `knowledge.capture.create`).
3. Check target scope: tenant + owning team + product/feature + individual assignment + classification + source ACL.
4. Enforce at repository/query layer and in retrieval candidate filtering **before model context construction**.
5. Record auditable decision where policy requires. Respond with nondisclosing 403/404 as appropriate.
6. Cache grants briefly; invalidate on membership/mentor changes; deny fail-open defaults.

## Test scenarios (negative cases mandatory)
- Learner guesses `/management/onboardings/{otherUserId}`: denied and no statistics leakage.
- Learner without `capture.create` invokes `POST /captures`: denied even if form hidden.
- Contributor attempts `/proposals/{id}/approve`: denied; self-review denied for restricted reports.
- Team lead queries another team's employee: denied, including exports and aggregates.
- Admin from Tenant A accesses knowledge/chunks of Tenant B: denied in API and Qdrant retrieval.
- Assistant asked for confidential PR from ungranted repo: refuses without revealing title/content.
- Revoked role or moved employee: old token/cache/AI retrieval cannot retain stale access beyond defined revocation SLA.
- Unpublished or rejected report is never returned as approved knowledge; authors may view their own drafts through separate APIs.
- Offline mobile pack cannot silently access a revoked machine procedure after sync/expiry.

## Decisions to validate
- Whether learner submission of knowledge is an opt-in permission, granted after probation/training, or available through separate Contributor role.
- Who may review critical industrial guidance and who signs off technical proficiency.
- Whether HR can read technical content by default (recommended: no).
