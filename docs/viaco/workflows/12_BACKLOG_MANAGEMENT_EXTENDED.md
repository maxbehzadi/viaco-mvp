# 12 — Management Hub missing and deeper operational tasks
> **Status:** target requirements pending repository audit. These tasks extend, not replace, IDs 04–07. Implementation is always one task per Codex run.

## M3 — Scope and lifecycle
- [ ] **MGE-01** Define manager vs mentor vs organization administrator management surfaces and capabilities. **Accept:** Mentor can see only assigned learners; learner no Management access.
- [ ] **MGE-02** Support cancellation, pause, reactivation and reassignment with effective dates. **Accept:** Progress and audit remain reconstructible.
- [ ] **MGE-03** Implement employee departure/deactivation and handover without deleting training evidence. **Accept:** Former employee login denied; retention policy applied.
- [ ] **MGE-04** Enforce manager team transfers, history and permission recalculation. **Accept:** Past manager cannot access transferred learner.
- [ ] **MGE-05** Implement assigned-person detail tabs: profile, assigned path, progress, blockers, mentor feedback, activity audit. **Accept:** Each tab queries scoped resources only.
- [ ] **MGE-06** Build configurable alert thresholds for overdue and blocked tasks. **Accept:** Time zone, business calendar and pause semantics tested.
- [ ] **MGE-07** Design cohort filters by team, role, start date, status, template version. **Accept:** Cohort counts reconcile with individual assignments.
- [ ] **MGE-08** Implement export of progress summaries with access-check on rows and fields. **Accept:** No unauthorized learner, note or source leaked.
- [ ] **MGE-09** Define learner data minimization and retention for performance reporting. **Accept:** No speculative productivity or motivation scoring.
- [ ] **MGE-10** Add manager accessibility/responsive and empty-state E2E cases based on provided mockup. **Accept:** Desktop and narrow viewport paths work.

## M4 — Manager authoring and analytics
- [ ] **MGE-11** Create path catalog with draft ownership, scope, version and review state. **Accept:** Unpublished paths cannot be assigned.
- [ ] **MGE-12** Add step authoring UI integration to Journey content editor without separate duplicate content store. **Accept:** Shared canonical lesson IDs and preview.
- [ ] **MGE-13** Implement bulk assignments with dry run and per-person result. **Accept:** Partial failures visible and retry idempotent.
- [ ] **MGE-14** Implement mentor assignment review and handover notifications without disclosing private answers. **Accept:** Notification contents minimized.
- [ ] **MGE-15** Define progress projection rebuild and reconciliation job. **Accept:** Rebuild equals event history and alerts mismatches.
- [ ] **MGE-16** Add management audit view for change actor, reason, time and previous/current state. **Accept:** Only authorized auditors view details.
- [ ] **MGE-17** Set KPI freshness and cache invalidation policies. **Accept:** Update visible within pilot SLO, no stale authorization.
- [ ] **MGE-18** Introduce tenant-configurable default journey policy and safe manual override. **Accept:** Override cannot grant forbidden sources.
