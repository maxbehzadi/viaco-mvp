# 22 — Local model routing and evaluation (v1.1)

## Scope and limitation
This document guides which **Codex CLI session/profile** an operator should start. `AGENTS.md` cannot switch the model inside an active session or call the LM Studio server by itself. Models advertised by `/v1/models` are not necessarily reliable tool-using coding agents; benchmark before edits.

## LAN provider
- OpenAI-compatible LM Studio API base: `http://192.168.1.70:1234/v1`.
- Coding candidate: `qwen2.5-coder-7b-instruct`.
- Reasoning candidate: `deepseek/deepseek-r1-0528-qwen3-8b` (do not assume autonomous tool reliability).
- Documentation candidate: `google/gemma-4-e4b`.
- Embedding candidate for VIACO product experiments: `text-embedding-nomic-embed-text-v1.5` (not a coding agent).
- **Do not use** `qwen3.5-4b-3d-coder` for VIACO; user reserves it for 3D animation.
- Never commit keys, secret environment values, server credentials, customer samples or request transcripts. Use local environment variables or the OS credential store. Rotate any credentials disclosed in conversation.

## Suggested routes
| Route | Examples | Validation |
|---|---|---|
| LOCAL | Read-only targeted source explanation, isolated UI, DTO, straightforward unit test | Run tests; spot-check generated changes |
| CLOUD | Identity, tenant isolation, privacy, approvals, RAG leakage, cross-module refactoring, architecture | Full boundary review + negative tests |
| LOCAL_WITH_CLOUD_REVIEW | Small implementation touching shared contracts | Local scoped tests + independent review |

## Benchmark gate (read-only first)
1. Confirm connectivity with `curl -sS http://192.168.1.70:1234/v1/models` from the Codex machine.
2. Check Codex CLI profile configuration and actual provider/model in session. Profile layout depends on installed CLI version.
3. Run a read-only task: identify stack from a few manifest files; forbid edits; inspect tool calls and cited paths.
4. Only then attempt a disposable isolated task branch, with tiny scope and deterministic tests.
5. Log model, context size, duration, observed tool reliability, failed tests, retries, and escalation.
6. Escalate after one meaningful failed correction or unsupported tools; do not loop indefinitely on local model failures.

## Guardrails
- Local HTTP over LAN is not encrypted: limit network exposure, trust boundary and use secure transport/tunnel when required.
- The user must explicitly authorize customer data processing location and external egress; do not infer privacy compliance solely from local hosting.
- Model routing controls *execution cost*, not task permissions. Permission matrix applies identically to all providers.
