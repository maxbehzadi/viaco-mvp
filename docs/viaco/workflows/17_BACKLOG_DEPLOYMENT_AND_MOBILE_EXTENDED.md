# 17 — Deployment delivery and industrial mobile extension
> **Status:** target requirements pending repository audit. These tasks extend, not replace, IDs 04–07. Implementation is always one task per Codex run.

## D1 — Environment-specific delivery
- [ ] **DPE-01** Create explicit support matrix SaaS/shared, dedicated cloud, on-prem online, hybrid and air-gapped qualification. **Accept:** Unsupported mode cannot be sold as supported.
- [ ] **DPE-02** Define installation profiles for CPU-only, local model GPU and remote model with resource estimation inputs. **Accept:** Sizing documented as measured or provisional.
- [ ] **DPE-03** Create installer preflight for OS/runtime, storage, ports, network, DNS, cert, clock, memory and AI provider. **Accept:** Readable failure summary before install.
- [ ] **DPE-04** Implement sealed offline image/model/dependency manifest when air-gap requested. **Accept:** Dependencies inventoried and updates rehearsed offline.
- [ ] **DPE-05** Define customer network segmentation, ingress/egress allowlist and supply-chain verification. **Accept:** Network scan confirms egress policy.
- [ ] **DPE-06** Implement environment readiness checks for connector reachability and disabled external AI. **Accept:** UI shows clearly unsupported connector in offline mode.
- [ ] **DPE-07** Design monitoring/export and support bundle with rigorous redaction. **Accept:** Customer can inspect every exported diagnostic item.
- [ ] **DPE-08** Define legal/controller-processor responsibilities and data residency checklist for hosting mode. **Accept:** Open contractual matters flagged, not assumed resolved.

## F1 — Industrial technician workflows
- [ ] **MEX-01** Model factory/site, machine family, asset and fault report with safety classification. **Accept:** Knowledge scoped to site/asset and permission.
- [ ] **MEX-02** Define technician permissions separate from developer Journey and knowledge publisher. **Accept:** Technician can report but cannot approve own repair procedure.
- [ ] **MEX-03** Create equipment QR code/deep-link flow with validation and spoofing resistance. **Accept:** Scanned asset cannot cross tenant/site.
- [ ] **MEX-04** Define service case/work order link and offline assignment reference. **Accept:** Case status preserved through sync conflicts.
- [ ] **MEX-05** Add verified equipment runbook display with PPE, hazards, stop conditions and revision. **Accept:** Unsafe or obsolete runbook blocked and flagged.
- [ ] **MEX-06** Create escalation/handoff when answer uncertain or hazard detected. **Accept:** App recommends human/safety procedure instead of speculation.
- [ ] **MEX-07** Model device enrollment, lost device, local encryption key and offline cache expiration. **Accept:** Lost/revoked device denied new data at next sync; offline exposure bounded.
- [ ] **MEX-08** Define safe attachments: camera photos, audio and location policy, plus redaction/retention. **Accept:** Sensitive media stored by tenant policy.
- [ ] **MEX-09** Develop offline conflict UI for stale procedure and rejected report. **Accept:** User is warned before acting on stale content.
- [ ] **MEX-10** Validate industrial use with gloves, noisy shop floor, intermittent internet and language needs. **Accept:** Representative device-based UAT completed.
