# Starting player simulator development with Codex

## Independent review of subscription Astra

The [Astra plan investigation](Astra-Subscription-Protocol.md) is closed. Follow the [recording and audit steps](Astra-Subscription-Audit.md#read-the-recordings) before reading the [live cases](Astra-Subscription-Live.md) and [recommendation](Astra-Subscription-Findings.md). No new trials, Qwen–Gemma or Campaign 2.

## Separate v4 follow-up

The [v4 guide](Caves-of-Ooo-OpenAI-Six-Way-Experiment-v4.md) authorized one study between campaigns. All eight assignments are closed. For an independent check, follow the [handoff](../HANDOFF.md) and [read-only commands](Six-Way-Audit.md#reproduce-without-a-model-or-game). Observe each private visible replay before opening investigator records, the [six-way comparison](Six-Way-Findings.md) or the [live outcomes](Six-Way-Live.md). Reconcile excluded opportunities and unresolved charges with the [ledger](Phase-Ledger.md#six-way-follow-up-v4). Keep Campaign 2 closed.

## Independent review of Campaign 1.5

Stop at this review. Campaign 2 needs separate authorization. The historical kickoff below describes the original development workflow.

1. On the recording Mac, inspect the two `visible.html` files under `~/coo-verification/player-simulator-v15/pilot-v15/life-*/`. Inspect the former guided and ordinary recordings in `~/coo-verification/player-simulator-v1/functional-v1/` the same way. Keep your own notes separate. Mark first opportunities, changed controls, apparent progress, unsuccessful attempts, later responses and any uncertainty before reading the builder's interpretations.
2. From Tools/PlayerSimulator with the [installed environment](../README.md#install-and-verify-offline), run `sh Review/offline.sh` on either platform. For a local review add `sh Review/offline.sh --recordings` as a second command. Reproduce the [historical checks](Campaign-1.5-Baseline.md#read-only-reproduction) at their own revision. Keep all raw output local. No launch, sampling, resealing or report generation is part of this review.
3. Inspect the private isolation records, pre-key images, dispatches, releases and results. Compare water by item ID and exact target after **every** selection, preview, cancellation and commitment. Check whether the operator and target stayed in place. Use the [review catalog](../README.md#campaign-15-evidence-on-the-recording-mac) to compare the unassigned response with the declared ones.
4. Try to disprove an interpretation. Compare the same origin and sampling seed with just the key history removed. Then keep the shorter history and change only the earlier image. Check the older hint and the current prompt separately. A different key has no measured consequence in a static trial. Look for useful repeats and progress elsewhere in both ordinary lives. Do not count multiple draws on one picture as independent worlds.
5. Read the [findings](Campaign-1.5-Findings.md), [ledger](Phase-Ledger.md#campaign-15) and [handoff](../HANDOFF.md). Report contradictions, excluded or unavailable data and what could not be verified. Apply the [review criteria](Campaign-1.5-Player-Simulator-Implementation-Guide.md#g3-apply-the-review-gate-and-stop) separately to engineering, behavior and human validity.

Use one dedicated development chat for the simulator and a separate read-only review chat. Keep the ongoing Caves of Ooo agent in its own checkout. The first deliverable is a short, replayable session in which an uninformed AI player makes its own choice, sees the result and responds.

## Start here

1. On the Mac with the game project, open the Caves of Ooo Git repository in Codex. Start a new chat, select **Worktree** and choose an up-to-date, clean `main` as the starting point. Leave any existing checkout and unsaved work alone.
2. Create the branch `feature/player-simulator` in that worktree. If the worktree starts at a detached commit, use **Create branch here**. If the branch already exists, continue in its owning worktree after checking its status. Keep simulator work separate from the game agent’s branch.
3. Use a high reasoning effort when the model offers it. For long-running work use Persistent mode where available or start the goal with `/goal`. Set a reasonable resource limit for the session.
4. Paste the [Codex kickoff prompt](Codex-Kickoff-Prompt.md) into the development chat. It points to the [complete implementation and validation brief](Caves-of-Ooo-Player-Simulator-Agent-Prompt.md). Both are already in the worktree. The kickoff covers only [Campaign 1](#four-campaigns) and stops after Phase 2.
5. Review the first demonstration before authorizing the next campaign. Keep the same development thread and handoff record for continuity. Each simulated player gets a fresh, restricted context.

For the interface details, see the official [worktree guide](https://learn.chatgpt.com/docs/environments/git-worktrees) and [long-running work guide](https://learn.chatgpt.com/docs/long-running-work).

## Project boundaries

Keep the simulator in this repository during early development so the builder can inspect the harness, game rules, tests and historical evidence together. Put the Python package under `Tools/PlayerSimulator/`. Isolate game-specific code behind an adapter so the simulator can later move to its own repository or support another game.

A worktree separates source files. Unity can still share saves, preferences, input directories and other resources across checkouts. Use a dedicated disposable build clone and a muted standalone with its own app identifier, product, save root, log and command directory. Check the actual persistent path and prove isolation before live play. Never attach to the owner's fullscreen game, active editor or another agent’s player.

Read [the existing harness instructions](../../PlayHarness/README.md) and inspect the scripts before using them. The reference build script synchronizes source directories **with deletion** into its target clone. The launcher can activate a window. Follow Phase 0 before running either. The driver’s state readout includes information the player should only discover on screen. Keep that readout private to the investigator.

Commit tested increments to the feature branch. Record the game and simulator revisions, commands, results and missing evidence at each checkpoint. Keep local saves, full traces, screenshots and secrets out of Git. Leave production gameplay changes to a separate game development task.

## Four campaigns

| Campaign | Phases | Review after | Evidence to review |
|---|---|---|---|
| [1. Functional player](Caves-of-Ooo-Player-Simulator-Agent-Prompt.md#campaign-1--functional-player) | 0–2 | [Phase 2](Caves-of-Ooo-Player-Simulator-Agent-Prompt.md#independent-review-after-phase-2) | Prove safe saves, autonomous screen-based play, offline replay and one traceable design finding. |
| [2. Human-like cognition](Caves-of-Ooo-Player-Simulator-Agent-Prompt.md#campaign-2--human-like-cognition) | 3–5 | [Phase 5](Caves-of-Ooo-Player-Simulator-Agent-Prompt.md#independent-review-after-phase-5) | Demonstrate how attention, habitual input, beliefs, learning, goals and personality affect actual choices. Include mistakes, a new use for a learned rule and a contrasting case. |
| [3. Player experience](Caves-of-Ooo-Player-Simulator-Agent-Prompt.md#campaign-3--player-experience) | 6–7 | [Phase 7](Caves-of-Ooo-Player-Simulator-Agent-Prompt.md#independent-review-after-phase-7) | Test forecasts of enjoyment, frustration, attachment and stopping. Check what the player remembers and does after an absence. |
| [4. Research platform](Caves-of-Ooo-Player-Simulator-Agent-Prompt.md#campaign-4--research-platform) | 8–10 | [Phase 10](Caves-of-Ooo-Player-Simulator-Agent-Prompt.md#independent-review-after-phase-10) | Compare design variants, evaluate predictions against held-out human evidence when available, and package a repeatable campaign runner. |

The [implementation brief](Caves-of-Ooo-Player-Simulator-Agent-Prompt.md) defines each phase’s tests and acceptance criteria. Stop at each checkpoint for [independent review](#independent-review-prompt). Address findings and obtain approval before starting another campaign. For later campaigns, set a fresh goal naming only the next phase range, the accepted baseline commit and the next review boundary. Retain the simple baseline so every added capability can be compared with it.

## Who does what

| Role | Responsibility |
|---|---|
| Development agent | Implements the simulator, runs tests, records evidence and maintains the handoff. |
| Independent reviewer | Checks commits and evidence, tries to disprove claims and flags gaps without modifying the branch. |
| Simulated players | Act on permitted views, controls and personal memories. Never receive the specification, source code or success criteria. |
| Game development agent | Investigates accepted game findings separately. Keeps game fixes independent of simulator validation. |

During active development, consider an hourly, read-only review of **new commits on the simulator branch**. Configure that separately when the reviewer can access the branch. A remote reviewer can only see published commits. If work stays local, review it locally. Preserve existing game review schedules. Avoid competing agents writing the same files.

### Independent review prompt

Use this in a separate review chat at a campaign boundary. Give the reviewer the campaign number, phase range, exact checkpoint and accepted baseline. For Campaign 1, use the pinned starting commit as the baseline.

```text
Review the completed player simulator campaign read-only. Read Tools/PlayerSimulator/Docs/Caves-of-Ooo-Player-Simulator-Agent-Prompt.md and the phase ledger. Compare the checkpoint with the previous accepted baseline. Check the actual code, tests and available evidence for each claimed gate.

Look for leakage into player context, unsafe save or input sharing, double-applied commands, scripted behavior counted as autonomous discovery, missing attempts and unsupported claims about human enjoyment. Check whether each new behavioral feature changes actual decisions. If evidence is private or unavailable, identify exactly what remains unverified.

Report findings in priority order with commit and file references, a reproduction or falsification test, and a recommendation on whether to advance or, after Campaign 4, accept the final handoff. Do not edit files, operate a live game, post comments or change any schedule.
```

## Model backends

Codex builds and reviews the software. The running simulator needs a separately configured inference backend. Do not assume a Codex subscription supplies programmatic inference for the Python application.

| Backend | First use |
|---|---|
| Recorded responses and synthetic fixtures | Offline development, regression tests and replay without inference cost. |
| A local vision-language model through LM Studio | Repeated experiments on the M5 MacBook Pro. Check image support, memory, pixel readability and latency. |
| A cloud vision-language model | Compare capability on the same tasks under approved data handling and spending limits. |

Keep one interface across providers. Compare actual gameplay, cost, reliability and observations per decision before settling on a default. Never supply hidden game state to compensate for weak vision. Keep paid calls disabled until a budget is configured.

## What to expect from the first demonstration

These are **target commands for the implementation agent to deliver**. They describe the interface to build. Use the tested equivalents in the simulator package README once it exists.

From the installed Python environment in `Tools/PlayerSimulator/`, start with offline checks.

```bash
python3 -m player_sim doctor --config configs/local.json
python3 -m player_sim fixtures verify --suite caves
python3 -m player_sim run --scenario opening --profile curious --mode silent --max-decisions 80 --dry-run
```

After preflight, run the scripted game isolation check without inference.

```bash
python3 -m player_sim isolate --config configs/local.json --scripted --live-game
```

Only after that passes for the current build, with the model and budget configured, run a fresh session.

```bash
python3 -m player_sim run \
  --scenario opening \
  --profile curious \
  --mode silent \
  --max-decisions 80 \
  --live-game \
  --live-model
```

Expect a separate rendered game window. Watch for a player choosing a character, entering the world, pursuing something that caught its interest and responding to the visible consequence. Preserve voluntary stops and failed attempts. A guided Tally or well demonstration can establish what the game did. It cannot replace the player's own unprompted sequence.

To inspect a run, use its actual ID from the output in place of `RUN_ID`.

```bash
python3 -m player_sim replay --run RUN_ID --offline
```

The reviewer should be able to follow the exact frames, inputs and receipts without another model call. A useful first finding distinguishes what the player saw, what actually happened and what remains uncertain about intent. If the model or Unity is unavailable, keep live gates open and demonstrate the offline path honestly.
