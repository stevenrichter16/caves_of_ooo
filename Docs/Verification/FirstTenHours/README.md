# First ten hours

[Assignment and gates](../../caves-of-ooo-first-ten-hours-agent-prompt.md) · [Phase 1 field notes](Phase1.md) · [Escort and yard](Yard.md) · [Kit trials and release](Kits.md) · [The tied row](Seed.md) · [The copy and the catch](Tine.md) · [Sella](Shelter.md) · [Sill](Sill.md) · [Four hands](Records.md)

**PASS · Phase 1** · Launch Line at dbdf8327b59d34487d81593c449d962b5fefe7d5, Assets 2229815b4a98240cada6340c24c0619fc1d96b6b. Try N → Warden, walk southwest, C and a direction at the stone steps, X then Details. Descend with Shift+period. Try the southern turn or skip the cellar and go west on the world map with Shift+comma.

**REWORK · Phase 2** · Margin on 16031f092, tested Assets 7ef63a02eb5c1bbb4e306efb0bb43014b2dedb1e. Both clay routes, Tine, Sella, Sill shop exchange, hand and paid repair, bridge letter, both Marrowstye reports, Hollin and Teodra played. Try west one on the map, C southeast at the well. Next repeat the new hand offer from Manual120, drain the inlet from Court90, try the desk on foot from Words3120, follow the local smith and porter and replay the early outing. Keep Pledge3560, Visit3620, Parcel3870. Phases 3–5 have not started. Phase 5 active time is zero.

| Journey | Ordinary informed exploration | Guided play | Controlled | Automated | Unverified |
|---|---|---|---|---|---|
| A · Clay | Recovered clay, restored well, revisited pan, cooked at oven. Opposite choice and basin on Flask | Boxed walk, spill, introduction, second crop, both repairs, parcel | — | Stale booking, carried access | Use meal under pressure |
| B · Cold harvest | Yard lichen harvest, retreat, second entrance and deep cache | — | — | — | Make and use coating |
| C · Timber | Shaped a haft, jammed the teeth | Moved a beam, used cache timber | — | Wedge checks | Full journey |
| D · Light | — | — | — | — | All |
| E · Shelter | — | — | — | — | All |
| F · Records | — | Quillhold reading, Sill sound, fifth hand, both rulings, words and key both orders | — | Giver, report, terminal custody | Register, remaining route |

## Reproduce a private Mac playtest

Use Unity 6000.3.4f1 and a clean source worktree at the listed commit. Follow [PlayHarness](../../../Tools/PlayHarness/README.md) with a private copy of that folder. In its build helper give the test a unique standalone application identifier as well as a unique product. On this machine the driver reports a persistent path named for the **identifier**. Check the ready file. Use an idle, dedicated verification clone with the local package dependencies installed. Build.sh replaces its Assets, Packages and ProjectSettings. Keep the clone, saves, logs, inputs, binaries and full image sequence private.

The local project root for this campaign is `~/coo-verification/first-ten-hours`. From its `source` worktree use `bash ../build NewLabel`, then `PLAY=NewLabel; source ../env; zsh ../bridge/launch.sh` in a persistent shell. In a second shell with the same PLAY and env, `bash ../bridge/keys.sh 'shot first'` captures the window. Use a new label for each build. For independent runs archive only the campaign directory while the player is closed. The private launcher waits for its child, redirects its log and allows a smaller viewport. The batch editor and player both use the repository HID workaround. The input driver is build-only. Nothing is installed in the owner's project.

Evidence means actual rendered play unless a different method is specified. A key entered through Unity Input System is not an OS key. Decisions during ordinary play use the rendered screens. The saved header, input timestamps and post-action state receipts identify seeds, costs and outcomes. Reports of enjoyment are design judgments by an informed agent.
