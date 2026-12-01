# VIACO BUSINESS MODEL, DOMAIN BOUNDARIES & ARCHITECTURE

## 1. BUSINESS PROBLEM & VALUE PROPOSITION
Enterprises lose critical operational and technical knowledge when engineers leave or work in silos, while new hires take months to onboard.
**VIACO** solves this by capturing verified daily technical/operational experiences (via Voice/Chat or Git/Jira), governing them through human SME approval, and delivering them through a **role-scoped 7-step Onboarding Journey** paired with a **zero-hallucination, ACL-enforced AI Mentor**.

### Target Demo Personas (B2B Enterprise Pilot)
1. **People Manager / HR Admin** (e.g., *Michael Gruber*): Uses **VIACO Hub (Management)** to onboard employees, assign role-based journeys, manage access grants, and monitor real-time completion KPIs.
2. **Experienced Engineer / Contributor** (e.g., *Alex Gruber*): Uses **VIACO Wissenshub (Knowledge Hub)** to report daily technical problems & fixes via voice/chat, verify AI-extracted insights, and submit for SME approval.
3. **New Hire / Onboarding Employee** (e.g., *Max Behzadi*): Uses **VIACO Journey** to progress through 7 structured steps (Company -> Products -> Partners -> Culture -> Team -> Technical Intro -> Handoff) with an interactive **VIACO AI Mentor** on the right panel.

## 2. CLEAR SEPARATION OF THE 3 CORE WEB FEATURES (DO NOT CONFUSE)
| Feature Module | German UI Title | Primary User | Core Responsibility | Forbidden Actions |
| :--- | :--- | :--- | :--- | :--- |
| **1. VIACO Hub (Management)** | `Onboarding Hub` / `Mitarbeiter im Onboarding` | People Manager / Admin | Assign journeys, view progress KPIs (`Aktiv`, `Diese Woche`, `Abschlussquote`), manage permissions (`Zugriffsverwaltung`), configure paths. | Must NEVER calculate KPIs from mutable counters (must derive from append-only `progress_events`). Must NEVER expose AI-inferred employee motivation scores as automated HR decisions. |
| **2. VIACO Wissenshub (Knowledge Hub)** | `Erfahrung erfassen` / `Wissensdatenbank` | Engineers / SMEs | Capture daily bugs/solutions via Voice (STT) or Text, review AI-extracted `Problem` & `Lösung`, confirm/edit, and route through SME approval before publishing. | Must NEVER publish or index into Qdrant without explicit human confirmation/approval. Must NEVER allow AI to invent root causes without `evidence_id`. |
| **3. VIACO Journey + VIACO AI** | `Onboarding Journey` + `VIACO AI` (Right Panel) | New Hires | Render pinned version of 7-step onboarding (`Über VIACO` to `Abschluss`), enforce step prerequisites, and answer questions scoped to current step + user ACL with exact citations (`Quelle`). | Must NEVER leak future locked steps, other tenants' data, or unauthorized repos. Must NEVER translate code snippets or identifiers. |

## 3. CANONICAL DATA & IMMUTABILITY RULES
1. **Source of Truth:** PostgreSQL holds canonical entities, immutable `knowledge_revisions`, `knowledge_evidence`, `org_relations`, and `outbox_events`. Qdrant is strictly a derived search index.
2. **Lifecycle State Machine:** `DRAFT` -> `SUBMITTED` -> `TRIAGED` -> `IN_REVIEW` -> `APPROVED` -> `PUBLISHED` (plus `REJECTED`, `SUPERSEDED`, `NEEDS_RECONCILIATION`).
3. **Versioning:** Editing a published Knowledge Unit creates `revision_no + 1` and marks the old revision `SUPERSEDED` via `SUPERSEDES` relation. Active `JourneyAssignments` stay pinned to their `template_version_id` unless forced-refreshed.
4. **Relationship Types (Strict):** `MEMBER_OF`, `REPORTS_TO` (acyclic), `MANAGES`, `OWNS`, `HAS_COMPONENT`, `IMPLEMENTS`, `ASSIGNED_TO`, `ABOUT_FEATURE`, `CAUSED_BY`, `RESOLVED_BY`, `SUPERSEDES`, `EVIDENCED_BY`, `REQUIRES`, `TEACHES`.

## 4. NON-TECHNICAL & COMPLIANCE REQUIREMENTS (GDPR / EU)
- **Data Minimization & Retention:** Raw voice audio files are encrypted at rest and purged automatically per tenant retention policy once the transcript is confirmed.
- **No External Training:** Tenant code, voice, and documents must never be sent to public LLM training endpoints.
- **Right to Erasure / Revocation:** Revoking a user or deleting a source immediately blocks access at the PostgreSQL ACL layer and emits an outbox tombstone event to purge Qdrant vectors and caches.