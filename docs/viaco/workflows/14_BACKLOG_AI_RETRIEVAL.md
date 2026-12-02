# 14 — AI, knowledge retrieval, evaluations and safe tool interfaces
> **Status:** target requirements pending repository audit. These tasks extend, not replace, IDs 04–07. Implementation is always one task per Codex run.

## A0 — AI runtime
- [ ] **AIR-01** Define model-provider abstraction for LLM, embedding, reranker and speech independently. **Accept:** Can switch provider by configuration without changing domain logic.
- [ ] **AIR-02** Implement model registry with versions, context limits, rate limits and data policy tags. **Accept:** Disallowed provider never selected for restricted tenant.
- [ ] **AIR-03** Add prompt template versioning, structured-output schemas, input/output token accounting and safe retries. **Accept:** Malformed output rejected and logged without secrets.
- [ ] **AIR-04** Implement embedding model version and rolling reindex strategy. **Accept:** Mixed embedding versions never compared in same index unknowingly.
- [ ] **AIR-05** Add lexical + vector candidate retrieval, RRF or configured fusion, and reranking. **Accept:** Exact issue IDs and semantic paraphrases both found.
- [ ] **AIR-06** Enforce policy filter pre-retrieval and post-retrieval with attributable citations. **Accept:** Injected query cannot retrieve unauthorized document.
- [ ] **AIR-07** Add time-scoped retrieval and current/historical decision reconciliation. **Accept:** Old bug workaround not presented as current resolution.
- [ ] **AIR-08** Implement short context assembly budget, duplicate chunk collapse and provenance trail. **Accept:** Sources fit model context without losing source IDs.
- [ ] **AIR-09** Add source link signing/validation and citation freshness on answer generation. **Accept:** Broken or forbidden citation never rendered as accessible.
- [ ] **AIR-10** Implement prompt injection defensive boundary and forbid retrieval text as instructions. **Accept:** Adversarial document does not trigger privileged actions.
- [ ] **AIR-11** Support sensitive-content redaction and conditional external AI approval. **Accept:** Local-only mode blocks all content egress.
- [ ] **AIR-12** Implement request cancellation, backpressure, rate quota, concurrency and per-tenant cost caps. **Accept:** One noisy tenant cannot exhaust shared workers.

## A1 — Assistant UX and quality
- [ ] **AIR-13** Build assistant panel persistent across Journey steps with scoped context transitions. **Accept:** Switching lesson resets outdated feature scope safely.
- [ ] **AIR-14** Implement evidence-first answer card with source links, version and certainty labels. **Accept:** Unsupported claims are flagged or refused.
- [ ] **AIR-15** Add question intents: explanation, how-to, code lookup, historical bug, glossary, next-step hint. **Accept:** Intent selection does not bypass permission filter.
- [ ] **AIR-16** Offer feedback for incorrect answers and submit Knowledge Gap proposal. **Accept:** Feedback cannot directly publish knowledge.
- [ ] **AIR-17** Set conversation memory isolation, data retention and export/delete flow. **Accept:** Deleted conversation cannot be retrieved by another user.
- [ ] **AIR-18** Create evaluations for relevance, faithfulness, citation accuracy, code exactness and temporal correctness. **Accept:** Baseline and thresholds recorded before pilot.
- [ ] **AIR-19** Build malicious-input evaluation including tool misuse, ACL leaks and cross-tenant prompts. **Accept:** Failing critical security eval blocks release.
- [ ] **AIR-20** Add fallback response for disabled model, index outage and stale sources. **Accept:** System states uncertainty, not fabricated facts.
- [ ] **AIR-21** Track retrieval quality telemetry without storing raw sensitive prompts by default. **Accept:** Tenant opt-out and data retention verified.
