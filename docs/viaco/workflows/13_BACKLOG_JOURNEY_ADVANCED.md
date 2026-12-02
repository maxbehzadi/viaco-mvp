# 13 — Deep Journey production workflow and adaptive curriculum
> **Status:** target requirements pending repository audit. These tasks extend, not replace, IDs 04–07. Implementation is always one task per Codex run.

## J4 — Detailed curriculum authoring
- [ ] **JDX-01** Define curriculum blueprint schema with 7 visual phases but arbitrary nesting, stable IDs and reusable items. **Accept:** Import 250 nested activities without schema changes.
- [ ] **JDX-02** Create separate content and assignment version IDs and an explicit publish freeze. **Accept:** Older assignment continues on pinned version.
- [ ] **JDX-03** Add content blocks for prose, media, code, architecture, logs, citations, warnings and tasks. **Accept:** Each block validates input shape and render capability.
- [ ] **JDX-04** Design content editor with draft autosave, revision compare and optimistic locking. **Accept:** Parallel edits produce resolvable conflicts.
- [ ] **JDX-05** Introduce content approval workflow distinct from knowledge publication. **Accept:** Knowledge reviewer cannot silently publish curriculum without grant.
- [ ] **JDX-06** Build lesson reference picker scoped to approved knowledge and source ACL. **Accept:** Unauthorized snippet never available in editor.
- [ ] **JDX-07** Implement phase and lesson prereq editor with graph validation and unresolved blockers. **Accept:** Cycles and missing reference rejected.
- [ ] **JDX-08** Create template cloning and reuse across team/product/feature without copying canonical knowledge. **Accept:** Fix to shared knowledge reaches consumers by defined refresh policy.
- [ ] **JDX-09** Add locale-specific variants and translation review/version metadata. **Accept:** Unreviewed translation flagged as draft.
- [ ] **JDX-10** Create curriculum preview as learner with synthetic scope, no bypass of real ACL. **Accept:** Restricted material masked in preview.
- [ ] **JDX-11** Define technical content refresh proposal from new PR/incident/feature revision. **Accept:** Existing published course not silently mutated.
- [ ] **JDX-12** Create impact report of changed knowledge on active lessons/learners. **Accept:** Affected version, learners and approval path visible.

## J5 — Learner experience and assessments
- [ ] **JDX-13** Build deep-link routing and resume point for every nested node. **Accept:** Reload and back button restore position.
- [ ] **JDX-14** Render prerequisites, next action, estimated effort and status per node. **Accept:** A blocked node cannot complete through API call.
- [ ] **JDX-15** Define reading-complete action separate from quiz/exercise completion. **Accept:** Mark-read does not satisfy mandatory assessment.
- [ ] **JDX-16** Implement quiz question bank with versioned questions, answer policies and no answer leakage. **Accept:** Server grades; client receives minimum needed fields.
- [ ] **JDX-17** Add attempts, cooldown, pass threshold, accommodations and secure audit. **Accept:** Unlimited client retries cannot bypass attempt policy.
- [ ] **JDX-18** Implement technical exercise submission with repo/link/file evidence and explicit validator integration. **Accept:** Untrusted code never executed in API/production context.
- [ ] **JDX-19** Create mentor feedback, request-revision, signoff and revocation flows. **Accept:** Mentor signoff requires scoped permission and reason.
- [ ] **JDX-20** Implement bookmarks, notes and optional learner feedback with privacy boundaries. **Accept:** Private notes not visible to manager by default.
- [ ] **JDX-21** Define resume and re-enrollment behavior when assignments are changed. **Accept:** No silent reset; migration decision recorded.
- [ ] **JDX-22** Define completion certificate/evidence export as optional tenant-configured outcome. **Accept:** Certificate issued only after required gates pass.
- [ ] **JDX-23** Implement batch/virtualized tree fetching, lazy search and canonical breadcrumb. **Accept:** Large technical path remains usable without full DOM rendering.
- [ ] **JDX-24** Run Journey keyboard, screen reader, mobile browser and multilingual acceptance checks. **Accept:** Mandatory actions reachable without mouse.

## J6 — Technical curricula at scale
- [ ] **JDX-25** Create software-developer track template: org → team → product → architecture → setup → feature → bugs → tasks. **Accept:** Every phase has explicit expected skills and evidence.
- [ ] **JDX-26** Create technician track template: site → asset → safety → device family → diagnostics → repair → reporting. **Accept:** Safety prerequisites cannot be skipped.
- [ ] **JDX-27** Define a technical lesson evidence contract for exact repo, commit, file, line, snippet checksum and validity. **Accept:** Wrong revision or missing permission fails closed.
- [ ] **JDX-28** Create error-pattern module with symptom, stack trace, affected version, confirmed diagnosis, workaround and fix. **Accept:** Unverified diagnosis is labeled as hypothesis.
- [ ] **JDX-29** Create feature-history timeline lesson module with source-linked PR, issue, release, decision and incident. **Accept:** Chronology and cause remain distinct.
- [ ] **JDX-30** Implement curriculum bulk authoring from knowledge with preview/approve queue and deduplication. **Accept:** 200 suggestions do not become 200 published lessons automatically.
- [ ] **JDX-31** Define 100–300-step fixture and performance/failure benchmark. **Accept:** Pagination, progress and assistant scoped retrieval pass test budget.
- [ ] **JDX-32** Implement stale and recalled safety-critical instruction banner and blocking mode. **Accept:** Revoked procedure cannot remain an active mandatory lesson.
