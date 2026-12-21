# First ten hours

[Assignment and gates](../../caves-of-ooo-first-ten-hours-agent-prompt.md) · [Phase 1 field notes](Phase1.md)

**REWORK · Phase 1A–C**. Launch FirstA from this checkpoint. On a fresh Stormcaller use L to inspect the sign just above the start, Enter then X. Tab for directions. Or head west to Sill. The crossing, flight past the guard, manual, jump and one paid delivery have been played. Next compare a stronger tool, quote changes and obstruction from Intact840, finish the clay decision and visit the yard. Other builds and the release replay remain open. Phases 2–5 have not started. Phase 5 active time is zero.

| Journey | Ordinary informed exploration | Guided play | Controlled | Automated | Unverified |
|---|---|---|---|---|---|
| A · Clay | Read bill, filled skin, descended, withdrew, recovered clay | Box to well | — | — | Acquire, invest, replace, use meal |
| B · Cold harvest | — | — | — | — | All |
| C · Timber | — | — | — | — | All |
| D · Light | — | — | — | — | All |
| E · Shelter | — | — | — | — | All |
| F · Records | — | — | — | — | All |

## Reproduce a private Mac playtest

Use Unity 6000.3.4f1 and a clean source worktree at the listed commit. Follow [PlayHarness](../../../Tools/PlayHarness/README.md) with a private copy of that folder. In its build helper give the test a unique standalone application identifier as well as a unique product. On this machine the driver reports a persistent path named for the **identifier**. Check the ready file. Use an idle, dedicated verification clone with the local package dependencies installed. Build.sh replaces its Assets, Packages and ProjectSettings. Keep the clone, saves, logs, inputs, binaries and full image sequence private.

The local project root for this campaign is `~/coo-verification/first-ten-hours`. From its `source` worktree use `bash ../build NewLabel`, then `PLAY=NewLabel; source ../env; zsh ../bridge/launch.sh` in a persistent shell. In a second shell with the same PLAY and env, `bash ../bridge/keys.sh 'shot first'` captures the window. Use a new label for each build. For independent runs archive only the campaign directory while the player is closed. The private launcher waits for its child, redirects its log and allows a smaller viewport. The batch editor and player both use the repository HID workaround. The input driver is build-only. Nothing is installed in the owner's project.

Evidence means actual rendered play unless a different method is specified. A key entered through Unity Input System is not an OS key. Decisions during ordinary play use the rendered screens. The saved header, input timestamps and post-action state receipts identify seeds, costs and outcomes. Reports of enjoyment are design judgments by an informed agent.
