# Codex kickoff for Campaign 1 — Functional player

Open a dedicated simulator worktree using the [setup guide](README.md). This prompt starts [Campaign 1](Caves-of-Ooo-Player-Simulator-Agent-Prompt.md#campaign-1--functional-player) of the [four development campaigns](README.md#four-campaigns). Paste the entire block below into the development chat. The [full implementation brief](Caves-of-Ooo-Player-Simulator-Agent-Prompt.md) is in this repository, so no attachment is required. Keep both documents out of simulated player contexts.

```text
/goal Complete Campaign 1 (Functional player, Phases 0–2) of the personalized human player simulator for Caves of Ooo. Stop after Phase 2 for independent review.

You are the dedicated simulator development agent. Read the entire specification at Tools/PlayerSimulator/Docs/Caves-of-Ooo-Player-Simulator-Agent-Prompt.md and the campaign guide at Tools/PlayerSimulator/Docs/README.md before implementation. Use the later campaigns as context for architecture decisions. Implement only Campaign 1.

Inspect applicable project instructions, the current repository, Tools/PlayHarness, existing tests and historical playthrough evidence. Record the pinned game revision. Establish a concise architecture and execution plan. Identify technical assumptions, verify them against the source and then implement the plan autonomously.

Work in Tools/PlayerSimulator/ on a dedicated feature branch in the simulator worktree. Prefer feature/player-simulator. Never switch another worktree's branch. Keep the Python runner independent of Unity behind a replaceable adapter. Use the existing standalone harness where safe. Confine necessary Unity integration to private build-only code.

Create and maintain these project files as you work.

- Tools/PlayerSimulator/AGENTS.md with concise local development conventions.
- Tools/PlayerSimulator/README.md with installation, execution and test instructions.
- Tools/PlayerSimulator/HANDOFF.md with the campaign, baseline and checkpoint revisions, progress, evidence, blockers, review status and the next command.
- Tools/PlayerSimulator/Docs/Phase-Ledger.md with versioned acceptance tests and results grouped by campaign and phase.
- Tools/PlayerSimulator/Docs/Architecture-Decisions.md with decisions and tradeoffs.

Preserve the existing full specification in Docs. Keep the guidance for builders and reviewers out of the player model's requests, history and retrieval sources.

Prioritize the smallest complete end-to-end implementation.

Phase 0. Prove isolation with a scripted test before enabling live model play. Demonstrate separate app identities, save locations, preferences, command directories and cold resumes. Refuse unsafe paths and collisions. Never interact with my personal game or saves, another agent's build or sessions, or the open Unity Editor. Do not change system audio, steal focus or use global input.

Phase 1. Run an uninformed player through a separate, muted, rendered standalone using only the permitted screenshot view and ordinary game controls. Verify the information boundary. Preserve all attempts. Demonstrate at least one uncoached interaction followed by a relevant response to its visible consequence. Replay the recorded sequence offline with inference disabled.

Phase 2. Separate the observer and investigator. Produce a traceable design finding with before and after evidence, a verified consequence, a deliberate control, uncertainty about intent where appropriate and the next discriminating test. Start with Tally or a well interaction. Preserve this simple player as a baseline.

Use a provider-independent model interface. Support offline fixtures, recorded responses and a real vision-capable backend. Require explicit live settings and enforce configured data and cost limits. Never hardcode gameplay knowledge, expected discoveries, successful solutions or desired player behavior into the player.

Leave production gameplay unchanged. Keep private evidence and credentials out of Git. Commit meaningful, verified increments to the feature branch. Do not merge into main, publish material externally, start scheduled tasks or begin Phase 3.

Resolve problems independently within scope. If an external dependency prevents live verification, finish all feasible offline work, mark the affected gates partial or blocked, and document the exact missing prerequisite. Do not substitute a scripted demonstration for an autonomous playthrough.

At the end, provide the following.

1. What is implemented and what remains.
2. What was demonstrated, separated by evidence type and phase.
3. Exact commits, installation instructions and reproducible test commands.
4. An inspectable real gameplay session and its offline replay, if achieved.
5. At least one evidence-backed design finding, if supported, with alternate explanations.
6. Remaining weaknesses, failed tests and architectural concerns.
7. What the independent reviewer should verify before recommending Campaign 2 (Human-like cognition, Phases 3–5).

Stop after Phase 2 for an independent quality review.
```
