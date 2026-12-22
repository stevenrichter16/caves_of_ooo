# Campaign 1 · Functional player

**Review status**  Phases 0 and 1 passed. Phase 2 remains open for the guided control. Work stops after Phase 2 for [independent review](Docs/README.md#independent-review-prompt). Human validity is untested. No personality, emotion, attention policy or learned behavior has been added.

The feature branch is `feature/player-simulator`. The pinned comparison base is `e7eeaf9f8b47b130c1f19697be3c66efb5d3509d` with Assets tree `e8d3cb0b13f968abce21103d8de7e8958db4ba6d`. Commit `acbdbecca` passed 71 offline tests. The [acceptance ledger](Docs/Phase-Ledger.md) records changes across versions. See [architecture](Docs/Architecture-Decisions.md), [findings](Docs/Findings.md) and the [complete original brief](Docs/Caves-of-Ooo-Player-Simulator-Agent-Prompt.md).

## Start the read-only review

After [installing](README.md#install-and-verify-offline) on the recording Mac, run `python3 -m player_sim audit-isolation --offline` first. It verifies the archived evidence without accessing a running process, current preferences or live save. The entire archive stays under `~/coo-verification/player-simulator-v1/`. The branch includes the synthetic r07 demonstration. A remote reviewer without the private archive cannot verify the live claims.

1. Check each original launch under `iso-1d157bb156c547ceac3c2b2b037f4e38/` against `results.jsonl`. Two fresh saves followed by cold A, B, A resumes used runner `c716a4738`. The recorded real-time sibling checks cannot be repeated from a snapshot alone.
2. Under `functional-v1/`, open `life-0233ea713f1d46599cea77680fe8c794/replay-1-5.mp4` or jump to step 4 in its `replay.html`. Compare the actual prompt, screen and key with the following view. Check steps 37–39 for the later C loop. Compare the independent second life `life-4759a47900af45e389ec1b256cc43ff8` at steps 1–8 and 55. Each run has a separate `visible.html` for reviewing pixels and inputs alone.
3. Review recorded calls using the [README commands](README.md#replay-and-review). Do not reseal observations or start a live run for review. Distinguish delivery to Unity's virtual keyboard from the game effect. Verify claim boundaries against the corresponding receipt pairs and reject any implied human intent.

## Evidence limits and failures

* Local Qwen3-VL 8B Instruct Q4_K_M on Ollama 0.40.25. Zero provider charges. Two baseline lives reached 80 decisions each. No unprompted exit. One failed Metal launch recorded no player input. The first complete run was its fresh retry. One separate synthetic image preflight checked the backend. Model latency exceeded some transient cues. Repeated inputs can reflect model behavior, ordinary movement or missed feedback.
* The disposable project excluded Editor MCP integration and promoted the pinned Newtonsoft dependency. Earlier attempts caught a legacy-folder collision, a failed mute check, ambiguous Unity focus, delayed preference persistence and a ledger argument error. The accepted builds required unique identities, native background confirmation and clean exits. The shutdown logs include a ComputeBuffer cleanup warning. Keep all affected records separate from behavioral evidence.
* The builder knew the development examples and supplied the visible notes before joining private records. The observer is software-separated. There is no proof against tampering by the account owner. Sampled fields can miss temporary effects, other actors, overlays and randomness outside the inspected Unity state. The game continues to render during inference.
* Playbacks reconstruct recorded choices, payloads and frames. They cannot reproduce sampling or re-execute an exact Unity instant. Tally is covered synthetically and Halvra remains a historical lead. Fresh held-out settings and all human data are reserved for later evaluation.
