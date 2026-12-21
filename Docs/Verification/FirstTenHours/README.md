# First ten hours

[Assignment and gates](../../caves-of-ooo-first-ten-hours-agent-prompt.md) · [Phase 1 field notes](Phase1.md) · [Escort and yard](Yard.md) · [Kit trials and release](Kits.md) · [The tied row](Seed.md) · [The copy and the catch](Tine.md) · [Sella](Shelter.md) · [Sill](Sill.md) · [Four hands](Records.md) · [The keeper and the filer](Bank.md) · [The second hatchet](Spare.md) · [Sill counters and ten encounters](Suppers.md) · [One sheaf or two](Sheaf.md) · [Phase 2 release](Cot.md)

**PASS · Phase 1** · Launch Line at dbdf8327b59d34487d81593c449d962b5fefe7d5, Assets 2229815b4a98240cada6340c24c0619fc1d96b6b. Try N → Warden, walk southwest, C and a direction at the stone steps, X then Details. Descend with Shift+period. Try the southern turn or skip the cellar and go west on the world map with Shift+comma.

**PASS · Phase 2** · Launch Cot, Assets 89b266aa174cef57cc5fc1cb51f5d715841228a7 on c60129d66. N → Hurler. Take the clay southeast. Meet Orven, repair the pan and show him the seam. Return through the glade and go north twice to choose what to tell Nella. Or pay eight and keep the first clay for the well.

**REWORK · Phase 3** · [Meal in a fight](Road.md) on Cot at 40743aa9d. [Fired flask and home garden](Rim.md) on Rim. [A blade for supper](Ice.md) on Rim. [Banks and Drift](Banks.md) on 4e1e98467. [Three matched returns and a barter trip](Thaw.md) on Loan. [Pinch and Roll](Pinch.md) on 1ab20af95. [First Cutbank return](BankWalk.md). [Trap and stakes](Brace.md) on Brace at faef48324. [Cash and contract](Booking.md) on Booking. Keep Fund16870, Gap42100, Contract30520 and Mended17390. [Three crossings](Ridge.md) on Ridge. Next check the timber lead, depleted tally and both repairs. Keep Frame9000, Hush24639, Wounded24786 and Free8150. Keep Thaw6330, Patch6490, Paid6760, Pinch6680 and Well2870. Phases 4–5 pending. Phase 5 active time is zero.

| Journey | Ordinary informed exploration | Guided play | Controlled | Automated | Unverified |
|---|---|---|---|---|---|
| A · Clay | Recovered clay, restored well, revisited pan, cooked at oven. Opposite choice and basin on Flask | Boxed walk, spill, introduction, second crop, both repairs, parcel under attack vs loose pulp and toast, fired flask, home crop and replacement clay | — | Stale booking, carried access, soil and water leads | Later regression |
| B · Cold harvest | Yard lichen harvest, slip, retreat, second entrance and deep cache | Sold lichen to the smith, Tine loan and catch, Stump cutlass, fought, thawed, ate it, retreated with both catches, blade/roast 2, fresh 5 or 2, distant net return, mixed cure, both forge choices, woven net and trap on one stock | — | Recovery, seasonal cast, heat, loan, oven | Later regression |
| C · Timber | Shaped a haft, jammed the teeth, cut both beams | Moved a beam, used cache timber, braced the bench, one-day patch, north paid, east warning, south pursuit, wove bedroll and slept, lasting rebuild vs brace, patch expiry, four-length sale, contract levy, three ways both directions, Vault and Calm | — | Wedge and placement checks | Timber lead and both repairs together |
| D · Light | — | — | — | — | All |
| E · Shelter | — | — | — | — | All |
| F · Records | — | Quillhold reading, Sill sound, fifth hand, both rulings, words and key both orders | — | Giver, report, terminal custody | Register, remaining route |

## Reproduce a private Mac playtest

Use Unity 6000.3.4f1 and a clean source worktree at the listed commit. Follow [PlayHarness](../../../Tools/PlayHarness/README.md) with a private copy of that folder. In its build helper give the test a unique standalone application identifier as well as a unique product. On this machine the driver reports a persistent path named for the **identifier**. Check the ready file. Use an idle, dedicated verification clone with the local package dependencies installed. Build.sh replaces its Assets, Packages and ProjectSettings. Keep the clone, saves, logs, inputs, binaries and full image sequence private.

The local project root for this campaign is `~/coo-verification/first-ten-hours`. From its `source` worktree use `bash ../build NewLabel`, then `PLAY=NewLabel; source ../env; zsh ../bridge/launch.sh` in a persistent shell. In a second shell with the same PLAY and env, `bash ../bridge/keys.sh 'shot first'` captures the window. Use a new label for each build. For independent runs archive only the campaign directory while the player is closed. The private launcher waits for its child, redirects its log and allows a smaller viewport. The batch editor and player both use the repository HID workaround. The input driver is build-only. Nothing is installed in the owner's project.

Evidence means actual rendered play unless a different method is specified. A key entered through Unity Input System is not an OS key. Decisions during ordinary play use the rendered screens. The saved header, input timestamps and post-action state receipts identify seeds, costs and outcomes. Reports of enjoyment are design judgments by an informed agent.
