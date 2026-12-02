# 15 — Additional sources, knowledge governance and operational data flows
> **Status:** target requirements pending repository audit. These tasks extend, not replace, IDs 04–07. Implementation is always one task per Codex run.

## I4 — Connectors beyond baseline
- [ ] **INT-01** Define connector credential onboarding, vault references, permission preview and revoke. **Accept:** Disconnect removes access and schedules purge.
- [ ] **INT-02** Define connector capability matrix for GitHub, Jira, Azure DevOps, GitLab, Confluence, SharePoint and file upload. **Accept:** Unsupported functions shown explicitly.
- [ ] **INT-03** Implement or document selected second pilot connector after GitHub with durable cursors. **Accept:** No duplicate ingestion and full source attribution.
- [ ] **INT-04** Handle webhook ordering, delivery retries, backfill reconciliation and source deleted/renamed events. **Accept:** Replay yields consistent current state.
- [ ] **INT-05** Persist external source ACL at ingestion and refresh after permission changes. **Accept:** Permission drift detection tested.
- [ ] **INT-06** Define source change diff/impact processing for downstream knowledge and Journey. **Accept:** Affected lesson flagged for review.
- [ ] **INT-07** Create upload import guardrails for PDFs/docs/recordings, file size, scanning, parsing quality and owner. **Accept:** Unsupported or password-protected file reports clear error.
- [ ] **INT-08** Support knowledge source provenance from chat, voice and imported document with individual evidence spans. **Accept:** Every published knowledge unit has traceable origin.
- [ ] **INT-09** Add idempotent index rebuild, dead-letter reprocessing and missing-embedding recovery. **Accept:** Recovery without duplicate knowledge units.

## I5 — Governance and authoring
- [ ] **GOV-01** Define organization seed intake wizard: company facts, history, teams, people, products and partners. **Accept:** Admin reviews all sections before publication.
- [ ] **GOV-02** Define structured org relation type dictionary, direction, inverse, validity and provenance rules. **Accept:** Self-referential invalid manager chain rejected.
- [ ] **GOV-03** Create knowledge ownership, review SLA, review queues and escalation responsibilities. **Accept:** Expired pending proposal surfaced to correct owner.
- [ ] **GOV-04** Implement conflict detection between old/current/simultaneous technical claims. **Accept:** Contradictions flagged; historical records retained.
- [ ] **GOV-05** Create amendment workflow for organizational facts with effective-dated validity. **Accept:** Org chart historical query matches previous date.
- [ ] **GOV-06** Add deprecation and recall workflow for unsafe/incorrect knowledge. **Accept:** Retired claim excluded from active assistant and lessons.
- [ ] **GOV-07** Introduce knowledge coverage/freshness metrics without surveillance scoring. **Accept:** Metrics aggregated with scoped visibility.
- [ ] **GOV-08** Define owner and reviewer delegation during absence and conflict of interest. **Accept:** No self-review where disallowed.
- [ ] **GOV-09** Implement cross-reference consistency check for feature, product and team links. **Accept:** Orphan relations reported for repair.
