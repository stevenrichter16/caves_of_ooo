# Campaign 1.5 · Investigation in progress

**F3 in progress.** First world closed cleanly after 60 decisions. The second registered world `life-f96429e0c40b4a7f8c62979a2985ea34` has started. Do not dispatch a key, start another game or repeat either assignment. Both use `18aba9ce14101db66a739a8ce4763718bf0ee726`. The first player supplied directions, traveled, and then left the same prompt open for 18 extra presses. Check the local first-world `visible.html` before the [review](Docs/Campaign-1.5-Findings.md#ordinary-play--first-world).

A–D passed. E lacks an approved alternative model and an independent ambient comparison. F1 has six reconciled water checks and one unassigned move away, with vacancy limitations. F2 includes two malformed responses and two failures in the unchanged core suite. No further calls after a02. Next finish its visible review, seal observer notes, reconcile, close the local campaign report, then assemble G2 and apply G3. No Campaign 2 work is authorized.

See the [baseline](Docs/Campaign-1.5-Baseline.md), [protocol](Docs/Campaign-1.5-Protocol.md), [findings](Docs/Campaign-1.5-Findings.md) and [ledger](Docs/Phase-Ledger.md#campaign-15). Check `pilot-v15-capacity.jsonl` before any next assignment. Never repeat an assignment, register again or replace evidence.

## Campaign 1 · Functional player

The handoff below describes the previously reviewed revision. Use [the historical export](Docs/Campaign-1.5-Baseline.md#read-only-reproduction) for its commands.

**Stopped for [independent review](Docs/README.md#independent-review-prompt).** Phases 0–2 passed the engineering gates. Human validity is untested. Phase 3 has not started. No live blocker remains on the recording Mac.

The branch is `feature/player-simulator`. Compare the pinned game and starting baseline `e7eeaf9f8b47b130c1f19697be3c66efb5d3509d` with the verified code checkpoint `1dfc9d3363acf1f0e7e4065339640d768504f165`. The Assets tree is `e8d3cb0b13f968abce21103d8de7e8958db4ba6d`. Preserve the **combined** request layout at this checkpoint as the candidate baseline for Campaign 2. The two original lives used the runner revisions below. Later audit changes did not change the player prompt.

[Installation and execution](README.md) · [complete brief](Docs/Caves-of-Ooo-Player-Simulator-Agent-Prompt.md) · [ledger](Docs/Phase-Ledger.md) · [decisions](Docs/Architecture-Decisions.md) · [findings](Docs/Findings.md)

## Start the read-only review

After installation, from Tools/PlayerSimulator on the recording Mac, run this first.

```sh
python3 -m player_sim audit-isolation --campaign functional-v1 --offline
```

All commands below are offline. Leave existing sessions alone. These checks launch neither Unity nor inference. No access to a running process, current preferences or live saves is needed. Do not reseal notes, repeat isolation or rebuild the reports. Without the private archive a reviewer can check the implementation and the synthetic fixture only.

| Phase | Status and evidence | First remaining concern | Check |
|---|---|---|---|
| 0 | Passed. Scripted runner `c716a4738`, two fresh domains, three cold resumes, 25 batches. Seven retained apps checked against 2,146 original script and assembly files. | A snapshot cannot repeat the real-time stopped-sibling check. | First command above, then `python3 -m player_sim audit-builds --campaign functional-v1 --offline` |
| 1 | Passed. Live model runners `8a91318a8` and `eedd0a41b`, 160 baseline decisions. Separate experimental `4d6a89524`, 80 decisions. One failed startup retained. | Stationary key loops, transient hints and slow inference limit conclusions. | `python3 -m player_sim replay --run life-0233ea713f1d46599cea77680fe8c794 --offline` |
| 2 | Passed. Four visible timelines reconciled, 313 complete adjacent pairs. Guided well runner `fb452fec2`, 73 steps. Offline cases include delayed effects and synthetic r07. | Guided evidence cannot measure discovery or accident frequency. | `python3 -m player_sim report --campaign functional-v1 --offline --check` |

The code checkpoint passed 77 unit tests and all eight [offline commands](README.md#install-and-verify-offline) in a new environment. Full game, runner, model and binary identifiers are in each local manifest and build audit. Exact runner commits are also in the [ledger](Docs/Phase-Ledger.md#v18--read-only-review-checkpoint).

## Evidence tour

The archive root is `~/coo-verification/player-simulator-v1/`. Inspect `iso-1d157bb156c547ceac3c2b2b037f4e38/results.jsonl` for the two save paths, settings and checksums. The order was new A and B, then cold A, B, A. Compare the game IDs, slot, turn, character, seed, inventory and sibling records.

Under `functional-v1/`, start with `report.md`. For each completed run look at `visible.html` before reading the reviewed `replay.html`. Space toggles the result. Expand the measurements for primary records. Each MP4 holds every view for two seconds. Use PNGs and timestamps for inspection.

1. `life-0233ea713f1d46599cea77680fe8c794` has a 12-second `replay-1-5.mp4`. Enter opened Shank aiming. An extra Enter left it active. Right Arrow answered the direction prompt, the log reported no visible target and the next Down Arrow moved the character. Try the Phase 1 command with `--before-step 4` to inspect the two images and the exact public instruction. Intending to move also fits the evidence. Compare 37–39 for the later C loop.
2. `life-4759a47900af45e389ec1b256cc43ff8` shows Q opening and closing the empty quest log and Tab opening Pause. See 1–8 and 55. The sampled input mode alone missed the overlay.
3. `life-bdae1251a08f463abea769306a676321` used a separately registered ordering of prior view, input and current view. Steps 5–80 repeated Down Arrow and kept moving across three zone boundaries. A different world prevents attributing this to message order.
4. `guided-97538dc561df476294a19e3aa2ec6065` contains `replay-60-73.mp4`. Check the villager's movement at 63, both declarations and the same target at 65 and 70. Compare step 73 with the flask and pool changes. The talk shortcut followed by Enter preserved four measures. An explicit pour transferred one. Retain the separate shortcuts. This does not justify removing bulk pouring or adding a confirmation to every interaction.

## Limits and disposition

* Local Qwen3-VL 8B Instruct Q4_K_M on Ollama 0.40.25 used 599,262 measured tokens in reconciled play. There were 242 reservations including a synthetic preflight and the failed Metal startup `life-095745ebac6e4ccb97810c7366d0aa7a`. It ended before any keyboard action. The first complete life was a new, linked retry. Provider charges were $0. All three model lives hit their caps. Median inference times were 18.13, 10.34 and 17.59 seconds.
* Only game screenshots, recent inputs and a neutral contract with optional broad interest entered model requests. Unity's virtual keyboard recorded press and release. The handler's interpretation still needs separate evidence. The builder supplied visible notes before joining private records and knew the development cases. Local hashes cannot prevent deliberate edits by the account owner. Effects between samples and other random streams can escape observation.
* The private build excluded Editor MCP and pinned Newtonsoft. Earlier failures involved a legacy folder, mute and focus checks, delayed preferences and a ledger error. A shutdown ComputeBuffer warning remains. The private server and owned players were stopped. The retained archive uses about 22 GiB including builds. Local inference files use another 6.5 GiB. The campaign itself is about 312 MiB.
* Playback reconstructs recorded replies and frames. Exact game re-execution and new model sampling remain separate future work. Tally has synthetic coverage and Halvra is a historical lead. No people, personalities, emotional simulation or human predictions were evaluated. Review isolation, context leakage, the uncoached response and the guided control before deciding on Phase 3. Preserve the baseline and treat the loops as a model limitation until stronger evidence emerges.
