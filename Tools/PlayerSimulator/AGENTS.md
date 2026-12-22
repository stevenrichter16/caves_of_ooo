# Player simulator conventions

* Read the [brief](Docs/Caves-of-Ooo-Player-Simulator-Agent-Prompt.md), [Campaign 1.5 guide](Docs/Campaign-1.5-Player-Simulator-Implementation-Guide.md), [ledger](Docs/Phase-Ledger.md) and [handoff](HANDOFF.md). Stop after Stage G. Phase 3 needs new authorization.
* Campaign 1 and the ten-hour evidence are immutable. Use the pinned export for historical checks. Seal visible observations before joining measurements. Register settings and charge every attempt before fresh local inference.
* Work under Tools/PlayerSimulator on a dedicated branch. Keep gameplay, other worktrees, shared Unity services, launchers, saves and system settings untouched.
* Use offline tests first. Require a fresh, muted, off-focus, simulator-owned player and a passing isolation check for real inference. Keep all private bundles, binaries and models out of Git.
* The player sees only normalized game pixels, its own recent actions and the public control contract. No source, test cases, engine text, paths, delayed feedback or evaluator instructions. Preserve failed attempts and uncertainty. Never retry an ambiguous key.
* Run python3 -m unittest discover -s tests and the README checks. Update the ledger, decisions and handoff with reproduction steps and evidence at each checkpoint.
