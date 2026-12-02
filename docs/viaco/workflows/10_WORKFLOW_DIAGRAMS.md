# 10 — Workflow diagrams (Mermaid, text-editable)

## Planning → audit → work one task
```mermaid
flowchart TD
  A[Read VIACO documents and mockups] --> B[Inspect repository read-only]
  B --> C[Gap and security audit]
  C --> D[Reconcile task status and priorities]
  D --> E[Select one unblocked XS/S task]
  E --> F[Implement and test]
  F --> G{Acceptance and security pass?}
  G -->|No| E
  G -->|Yes| H[Update task ledger and decisions]
  H --> I[Stop and request next task]
```

## Rights are separate capabilities
```mermaid
flowchart LR
  U[Authenticated employee] --> J[Own Journey]
  U -. explicit grant .-> C[Create Knowledge Draft]
  C --> R[Independent Reviewer]
  R --> P[Publish Approved Version]
  U -. manager grant and resource scope .-> M[Management Hub]
  J --> A[Scoped AI assistant]
  A --> K[Authorized Published Knowledge]
```

## Knowledge + Journey architecture
```mermaid
flowchart TB
  S[Initial organization seed] --> V[Versioned Knowledge Core]
  G[GitHub Jira Docs] --> I[Ingestion and Evidence]
  I --> V
  C[Chat Voice Capture] --> Q[Transcribe Extract Review]
  Q --> V
  V --> DB[(PostgreSQL and source storage)]
  V --> IX[(Hybrid semantic search index)]
  DB --> JR[Journey curriculum publication]
  IX --> AI[Scoped VIACO Assistant]
  JR --> L[Employee learning and checkpoints]
  AI --> L
  L --> PM[Progress events]
  PM --> MG[Authorized Management aggregates]
```

## Deep technical curriculum
```mermaid
flowchart TD
  T[Journey Template Version] --> P[Seven top-level UX phases]
  P --> X[Technical Phase]
  X --> S[Sections: architecture, services, features]
  S --> L[Lessons: versioned reusable knowledge]
  L --> A[Activities: code, errors, incidents, exercises]
  A --> C[Checkpoints: quiz, evidence, mentor sign-off]
  C --> E[Append-only progress events]
```
