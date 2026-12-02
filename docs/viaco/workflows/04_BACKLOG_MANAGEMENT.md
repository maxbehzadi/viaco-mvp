# 04 — Management Hub: first feature, broken into vertical slices

Based on screenshot: sidebar overview, onboarding hub, add person, access management, onboarding paths; KPI cards; searchable/filterable employee list; detail panel showing mentor, dates and seven high-level stages. Screenshot's 'development/motivation/proactivity' percentages require independent evidence and scoring policy — **not MVP facts**.

## Slice M0 — Foundations and read-only Management
- [ ] **MGT-01** Resolve actual authenticated tenant and current actor. **Depends:** ID-01..04. **Accept:** no tenant from arbitrary request header accepted.
- [ ] **MGT-02** Define `people`, `memberships`, `teams`, `roles` data contracts. **Accept:** scoped FK and duplicate protection.
- [ ] **MGT-03** Define `JourneyTemplateVersion`, `Assignment`, `MentorLink`, `ProgressEvent` contracts and migrations. **Accept:** version pin + referential integrity.
- [ ] **MGT-04** Seed development fixtures across two tenants and three teams. **Accept:** predictable scoped test data.
- [ ] **MGT-05** Implement authorization for `management.onboarding.read`. **Accept:** nonmanagers denied server-side.
- [ ] **MGT-06** Implement paginated list API filtered by authorized people. **Accept:** stable cursor ordering and no cross-tenant results.
- [ ] **MGT-07** Implement search by person and filters for team, path and status. **Accept:** documented query semantics + filter tests.
- [ ] **MGT-08** Implement list UI table including loading/empty/error states. **Accept:** accessible table with auth-safe conditional actions.
- [ ] **MGT-09** Implement read-only person detail API with assignment and mentor. **Accept:** no private fields beyond grant.
- [ ] **MGT-10** Implement detail drawer with high-level steps. **Accept:** URL selection, keyboard navigation and stale selection handling.
- [ ] **MGT-11** Create append-only progress event structure with idempotency key. **Accept:** duplicate submit yields one event.
- [ ] **MGT-12** Compute progress projection from weighted mandatory activities (not fixed chapter count). **Accept:** recalculation from events matches UI.
- [ ] **MGT-13** Define KPIs 'active', 'started this week', 'completed in window', 'overdue'. **Accept:** formulas, time zones and empty-denominator policy documented.
- [ ] **MGT-14** Implement scoped aggregate API and KPI cards. **Accept:** totals consistent with authorized list and regression fixtures.

## Slice M1 — Person onboarding workflow
- [ ] **MGT-15** Create/invite person form with validations and duplicate identity handling. **Accept:** no invitation for conflicting tenant membership.
- [ ] **MGT-16** Integrate SSO existing account vs invitation state. **Accept:** links correct identity; no duplicated user record.
- [ ] **MGT-17** Assign department, team, role and employment metadata with effective dates. **Accept:** permissioned changes audit-logged.
- [ ] **MGT-18** Assign scoped mentor; ensure mentor can access only assigned learners. **Accept:** revoke old mentor access immediately upon reassignment.
- [ ] **MGT-19** Build versioned onboarding path catalog (draft/published/retired). **Accept:** only published versions assignable.
- [ ] **MGT-20** Select path based on team, job family, skill level, location and product. **Accept:** default recommendation never silently grants rights.
- [ ] **MGT-21** Create assignment with start/due date and template version. **Accept:** repeated request idempotent; snapshot pinned.
- [ ] **MGT-22** Implement edit/reassign/withdraw flows with audit trail. **Accept:** previous progress preserved or explicitly migrated.
- [ ] **MGT-23** Display overdue, blocked and next action status. **Accept:** derived from clear policy and dates.
- [ ] **MGT-24** Implement reminders to learner/mentor (opt-in/tenant policy). **Accept:** no sensitive lesson content in notifications.

## Slice M2 — Templates, quality and operations
- [ ] **MGT-25** Create template editor for high-level stages and nested sections. **Accept:** no 7-step physical schema limit.
- [ ] **MGT-26** Define prerequisite edges, milestones, mandatory/optional and weighted completion. **Accept:** cycle detection in dependencies.
- [ ] **MGT-27** Implement preview-as-learner **without** bypassing ACL. **Accept:** restricted resources never shown.
- [ ] **MGT-28** Publish new curriculum version and immutable assignment policy. **Accept:** existing assignments not rewritten.
- [ ] **MGT-29** Expose blocker annotations and mentor comments with scope. **Accept:** learner sees only intended notes.
- [ ] **MGT-30** Provide export/audit trail with field-level redaction. **Accept:** scoped export equals authorized API view.
- [ ] **MGT-31** Add aggregate tests for large technical tracks (>100 substeps). **Accept:** no slow full-tree response on list view.
- [ ] **MGT-32** Review whether qualitative motivation/proactivity metrics are lawful, meaningful and supported; otherwise omit. **Accept:** no invented employee scores.

## Management gate
A manager can invite and assign a new employee and monitor *authorized* progress; a learner cannot access a manager API; changing a path/version or mentor does not corrupt history. **Only after M0/M1 slice validation proceed to full Capture/Journey.**
