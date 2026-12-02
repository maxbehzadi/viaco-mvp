# 06 — Journey engine and deep technical onboarding backlog

**Key design:** Seven visual top-level phases in the mockup are *navigation groups*, NOT seven database steps. Technical onboarding can contain 100+ nested lessons, activities, checkpoints and evidence-linked code cases without UI or schema redesign. The exact seven headings must be verified against current UI/content; do not treat demo copy as canonical.

## J0 — Content hierarchy, identity, authorization
- [ ] **JRN-01** Define versioned `JourneyTemplate → Phase → Section → Lesson → Activity → Checkpoint`, each with stable IDs, ordering and tenant scopes. **Accept:** nesting supports 100+ technical activities; no hardcoded array of seven lessons.
- [ ] **JRN-02** Define audience targeting (department/team/role/product/feature/experience level) and applicability rules. **Accept:** wrong team cannot access restricted content.
- [ ] **JRN-03** Define lesson types: text, markdown, video/link, code, architecture, runbook, quiz, exercise, mentor sign-off and feature incident walkthrough. **Accept:** renderer contract validated per type.
- [ ] **JRN-04** Define prerequisites as acyclic directed dependencies, optional/mandatory status, weighting and estimated effort. **Accept:** cycle rejected; no impossible completion configuration.
- [ ] **JRN-05** Implement template draft/publish/version snapshot and pinned assignments. **Accept:** publishing changes does not silently rewrite active assignments.
- [ ] **JRN-06** Enforce `journey.view_own` on API; `management.*` denied by default for learners. **Accept:** learner can read own Journey but not employees/progress admin endpoints.
- [ ] **JRN-07** Implement learner's assigned Journey list and current assignment endpoint. **Accept:** own data only; no tenant leakage.
- [ ] **JRN-08** Build Journey route/shell and seven-group navigation based on current mockup. **Accept:** correct deep link and accessible keyboard state.
- [ ] **JRN-09** Implement phase/section/lesson sidebar with expanded/collapsed state and 100+ item virtualization or pagination. **Accept:** usable with large technical path.

## J1 — Progress and checkpoints
- [ ] **JRN-10** Implement lesson view with appropriate renderer and citation/source cards. **Accept:** approved source version linked.
- [ ] **JRN-11** Implement per-activity completion policy: `read_confirmed`, `quiz_pass`, `exercise_verified`, `mentor_signoff`, `task_verified`. **Accept:** user cannot self-approve mentor-only checkpoint.
- [ ] **JRN-12** Record append-only progress events with idempotency keys and actor. **Accept:** duplicate click no double-count.
- [ ] **JRN-13** Compute weighted progress at activity/section/phase/template levels. **Accept:** 100 activities aggregate without rounding inconsistencies.
- [ ] **JRN-14** Implement next-eligible-activity resolver using prerequisites. **Accept:** blocked lessons not marked complete.
- [ ] **JRN-15** Resume learning from last eligible activity, with bookmark support. **Accept:** refresh and second device preserve progress.
- [ ] **JRN-16** Implement mentor review task and signoff. **Accept:** only assigned authorized reviewer can approve.
- [ ] **JRN-17** Define failed quiz retry/cooldown and override policy. **Accept:** audit records override.
- [ ] **JRN-18** Include progress UI status (not started/in progress/blocked/completed/overdue). **Accept:** matches backend derived state.
- [ ] **JRN-19** Provide assessment accessibility and multilingual content fallback. **Accept:** missing translation does not silently switch permissions.

## J2 — Technical journey depth (repeatable template, NOT 100 bespoke implementations)
- [ ] **TEC-01** Define product overview unit: business goal, user flow, architecture context. **Accept:** each claim linked to source.
- [ ] **TEC-02** Define repository orientation unit: service map, module ownership, main execution paths. **Accept:** commits/paths available and scope-checked.
- [ ] **TEC-03** Define environment/setup lesson including approved commands, secrets handling, known startup errors. **Accept:** no real credentials rendered.
- [ ] **TEC-04** Define feature profile: current behavior, API, database changes, runtime dependencies, owning team. **Accept:** reflects pinned approved knowledge snapshot.
- [ ] **TEC-05** Define feature timeline lesson with issue → PR → commit → release → decision links. **Accept:** no invented causal links.
- [ ] **TEC-06** Define recurring bug card: symptom, trigger, impact, root cause evidence, fix, prevention, detection, affected versions. **Accept:** uncertain RCA labeled explicitly.
- [ ] **TEC-07** Define verified code snippet representation with language, file path, commit SHA, line range and repository ACL. **Accept:** snippet exact at referenced revision; no LLM-fabricated 'real code'.
- [ ] **TEC-08** Define stack trace/error unit with sanitized output, environment and version. **Accept:** secrets/PII redacted.
- [ ] **TEC-09** Define step-by-step debugging exercise sandbox expectations and verification evidence. **Accept:** no automatic execution against production.
- [ ] **TEC-10** Define change-a-feature guided exercise and test checklist. **Accept:** learner submits verifiable evidence without granting repo write via assistant.
- [ ] **TEC-11** Define release/incident/runbook learning with incident severity and responsible owner. **Accept:** expired procedures flagged and not presented as current.
- [ ] **TEC-12** Implement technical content bulk import/template builder to generate *hundreds of steps* from approved knowledge units while preserving human review. **Accept:** each generated step requires approval and preserves provenance.
- [ ] **TEC-13** Add content dedup/reuse by knowledge version to avoid creating same technical exercise for multiple features. **Accept:** one reusable lesson can be referenced by multiple paths.
- [ ] **TEC-14** Add automatic stale-content detection on source version/feature changes. **Accept:** impacted lessons flagged; completed learners not silently rewritten.
- [ ] **TEC-15** Track knowledge gaps uncovered during learner questions/exercises. **Accept:** proposed gap routes to authorized reviewer rather than auto-publication.

## J3 — Contextual right-side VIACO AI
- [ ] **AST-01** Pass tenant, authenticated user, assignment ID, template version, current lesson, product, feature and access claims as trusted server-side context. **Accept:** client cannot forge wider scope.
- [ ] **AST-02** Retrieve only published, approved and ACL-authorized technical/organizational knowledge, with exact code/issue identifiers through hybrid search. **Accept:** forbidden documents never enter prompt.
- [ ] **AST-03** Provide answer with evidence links and temporal status ('current', 'historical', 'uncertain'). **Accept:** unsourced technical root cause not stated as fact.
- [ ] **AST-04** Prefer exact code citations (file/SHA/line) and versioned snippets; no arbitrary source execution. **Accept:** source links verified and safe.
- [ ] **AST-05** Offer step-specific help, hints, explanations and cited next references without granting completion or privileged management actions. **Accept:** prompt injection cannot bypass permissions.
- [ ] **AST-06** Persist user-scoped conversation references with configurable retention and consent. **Accept:** no cross-user disclosure.
- [ ] **AST-07** Add grounded-answer evaluation set across org, feature, code, errors, ACL and conflicting versions. **Accept:** regression test suite before pilot.
- [ ] **AST-08** Define abstention, inaccessible source and stale-source UX. **Accept:** clear refusal or uncertainty not fabricated resolution.

## Journey release gate
- New learner opens assigned Journey but receives 403 on Management and publish/review APIs.
- Manager sees scoped progress but does not automatically see private mentor/learner conversation.
- 150 technical activities can be created through repeated templates; navigation, prerequisite engine and progress remain correct.
- An outdated technical fix is presented as historical; current answer identifies newer approved resolution.
- Every technical code/incident claim has a valid approved source or is marked unverified.
