# 11 — Platform foundations: identity, tenancy, configuration, policy, shared UX
> **Status:** target requirements pending repository audit. These tasks extend, not replace, IDs 04–07. Implementation is always one task per Codex run.

## F0 — Repository and engineering baseline
- [ ] **PLT-01** Inventory actual packages, run targets, frameworks, dependency managers, environments and entrypoints. **Accept:** Inventory cites path:line and reproducible commands.
- [ ] **PLT-02** Identify and remove secrets from tracked artifacts using safe rotation procedure, never print values. **Accept:** Secret-scan baseline passes; leaked credentials queued for rotation.
- [ ] **PLT-03** Record existing database schema and migrations, seed scripts and real ownership. **Accept:** ERD backed by migrations; unknown tables flagged.
- [ ] **PLT-04** Establish minimum build, lint, typecheck, unit and integration CI commands. **Accept:** CI baseline reproducible on clean branch.
- [ ] **PLT-05** Add controlled development/test environment configuration with no production dependency. **Accept:** Tests run without production tokens or data.
- [ ] **PLT-06** Define ADR template, bounded contexts and public module dependency rules. **Accept:** Dependency cycle check or architecture test added.
- [ ] **PLT-07** Define API error envelope, validation convention, cursor pagination, dates, versioning and correlation ID. **Accept:** Contract fixtures cover 200/400/401/403/404/409/429/500.
- [ ] **PLT-08** Define stable IDs, UTC storage, tenant time zone rendering and soft-delete policy. **Accept:** Date boundary and deletion tests documented.
- [ ] **PLT-09** Decide existing stack retention vs replacement based on audited evidence and migration risk. **Accept:** Decision log lists keep/refactor/replace per subsystem.

## F1 — Tenant and identity lifecycle
- [ ] **IAM-01** Define tenant onboarding, suspended, active and deleted states. **Accept:** Suspended tenant loses session access; state transitions audited.
- [ ] **IAM-02** Implement OIDC/SSO login or verified existing auth adapter, token validation and audience/issuer checks. **Accept:** Forged/expired/wrong audience token rejected.
- [ ] **IAM-03** Resolve tenant from authenticated membership, never arbitrary client-selected ID alone. **Accept:** Cross-tenant ID substitution yields 403/404.
- [ ] **IAM-04** Model multi-membership and effective-dated user/team/role assignment. **Accept:** Same person can have separate tenant-specific grants.
- [ ] **IAM-05** Define granular capability registry (view, create, review, publish, assign, manage, audit). **Accept:** No implicit grant from UI visibility or role name.
- [ ] **IAM-06** Implement resource-scoped policy evaluation for team, learner, source, product and feature. **Accept:** Matrix tests prove allow and deny cases.
- [ ] **IAM-07** Implement source ACL inheritance and revocation path to retrieval and caches. **Accept:** Revoked resource becomes inaccessible immediately or within defined tested SLA.
- [ ] **IAM-08** Implement invitation activation, expiry, duplication and revocation. **Accept:** Expired token cannot activate; invited user has no premature grants.
- [ ] **IAM-09** Implement session termination, role change and forced access revocation semantics. **Accept:** Old session cannot retain former manager grants.
- [ ] **IAM-10** Add privileged-action reauthentication/MFA policy where configured. **Accept:** Sensitive admin changes meet tenant policy.
- [ ] **IAM-11** Support tenant-level service accounts with narrow scopes and rotation. **Accept:** Connector/worker cannot act as unrestricted admin.
- [ ] **IAM-12** Audit cross-tenant FK constraints, row filters, object-store prefixes and vector filters. **Accept:** Adversarial direct-ID tests pass in all stores.

## F2 — Common product UI
- [ ] **UX-01** Implement reusable app shell/navigation with capability-driven route guards and server-denial states. **Accept:** Journey-only user never sees manager actions and API still denies.
- [ ] **UX-02** Create shared loading/empty/error/offline/permission states and accessible notifications. **Accept:** Screen-reader and keyboard smoke tests pass.
- [ ] **UX-03** Define German/English UI localization and content locale fallback; plan RTL only where supported. **Accept:** Fallback does not alter content ACL or state.
- [ ] **UX-04** Implement search, filter and pagination primitives used across lists. **Accept:** Single reusable behavior, no duplicated query logic.
- [ ] **UX-05** Create audit-safe global error boundary, telemetry opt-out policy and support ID. **Accept:** No private text or token appears in client telemetry.
