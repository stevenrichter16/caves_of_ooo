# First ten hours

[Discoverability notebook](Discoverability.md) · [Assignment and gates](../../caves-of-ooo-first-ten-hours-agent-prompt.md) · [Phase 1 field notes](Phase1.md) · [Escort and yard](Yard.md) · [Kit trials and release](Kits.md) · [The tied row](Seed.md) · [The copy and the catch](Tine.md) · [Sella](Shelter.md) · [Sill](Sill.md) · [Four hands](Records.md) · [The keeper and the filer](Bank.md) · [The second hatchet](Spare.md) · [Sill counters and ten encounters](Suppers.md) · [One sheaf or two](Sheaf.md) · [Phase 2 release](Cot.md)

**PASS · Phase 1** · Launch Line at dbdf8327b59d34487d81593c449d962b5fefe7d5, Assets 2229815b4a98240cada6340c24c0619fc1d96b6b. Try N → Warden, walk southwest, C and a direction at the stone steps, X then Details. Descend with Shift+period. Try the southern turn or skip the cellar and go west on the world map with Shift+comma.

**PASS · Phase 2** · Launch Cot, Assets 89b266aa174cef57cc5fc1cb51f5d715841228a7 on c60129d66. N → Hurler. Take the clay southeast. Meet Orven, repair the pan and show him the seam. Return through the glade and go north twice to choose what to tell Nella. Or pay eight and keep the first clay for the well.

**PASS · Phase 3** · [Release circuit and earlier checkpoints](Circuit.md). Launch Thumbprint at 774068f274e83e290bfaff822934ea3cd66a63a4, Assets c7261e5f0bcbd80a3eca2a5ea70a8a4e528fb4ca. Try Classic, follow the notice southeast and see what Orven will sell. Alternatives include an empty pan and a free oven. [The porter](Minn.md) is a controlled demonstration. No natural rescue seen.

**PASS · Phase 4** · [Sidelight and gate evidence](Sidelight.md), Assets df2710484db6d442327efcbb2aab0e7826fa85ac on 4b3c75a38634d4838e74fc7bced8dbdb04b636a3. N → Duelist. Shift+comma, west, Shift+period. Look for a gate, a rack and someone doing a round at Sill. If the shop is working, compare keeping food and offering it. Or ask about the well.

**REWORK · Phase 5A** · [Brinna](Reed.md). Sidelight, Roam01, Hurler 246653713. F5 ReedA at 240. Active 0:05:32 of 10:00:00. Continue west from the south wall with the raw meat. No contrast run or release verdict yet.

| Journey | Ordinary informed exploration | Guided play | Controlled | Automated | Unverified |
|---|---|---|---|---|---|
| A · Clay | Recovered clay, restored well, revisited pan, cooked at oven. Opposite choice and basin on Flask | Boxed walk, spill, introduction, second crop, both repairs, parcel under attack vs loose pulp and toast, fired flask, home crop and replacement clay | — | Stale booking, carried access, soil and water leads | — |
| B · Cold harvest | Yard lichen harvest, slip, retreat, second entrance and deep cache | Sold lichen to the smith, Tine loan and catch, Stump cutlass, fought, thawed, ate it, retreated with both catches, blade/roast 2, fresh 5 or 2, distant net return, mixed cure, both forge choices, woven net and trap on one stock | — | Recovery, seasonal cast, heat, loan, oven | — |
| C · Timber | Shaped a haft, jammed the teeth, cut both beams | Moved a beam, used cache timber, braced the bench, one-day patch, north paid, east warning, south pursuit, wove bedroll and slept, lasting rebuild vs brace, patch expiry, four-length sale, contract levy, three ways both directions, Vault and Calm, treatment under attack, both repairs, stored kit, directions | Gas grenade and two pad timings | Wedge, payments, depletion, route, combined cure and dagger access | — |
| D · Light | Found the pen, traced the return | Blocked approach vs two gourds, press, purchase, saved shift, dark vs supplied lamp, torch, next lot, report, both copies, Hollin before help | — | Counter, health, stock, gate, press, mixed liquids, stale bills and consignment | — |
| E · Shelter | Lost an arm, escaped, safe trap, built a fire under a live dive | Trap, Sill barter, outer bank, fatal wait, Minn and bird in Wellmeet | Paid rejoin, blocked shelter, Stay, late response and feeding | Ground, rest, dive, HUD, care, custody | No natural worker rescue observed |
| F · Records | — | Quillhold reading, Sill sound, fifth hand, refusal, late payment, both rulings, words and key both orders, descent, reversed seal, death, retreat, both delivery prices, witnessed visit, all three resolutions and reports | — | Giver, report, terminal custody | — |

## Reproduce a private Mac playtest

Use Unity 6000.3.4f1 and a clean source worktree at the listed commit. Follow [PlayHarness](../../../Tools/PlayHarness/README.md) with a private copy of that folder. In its build helper give the test a unique standalone application identifier as well as a unique product. On this machine the driver reports a persistent path named for the **identifier**. Check the ready file. Use an idle, dedicated verification clone with the local package dependencies installed. Build.sh replaces its Assets, Packages and ProjectSettings. Keep the clone, saves, logs, inputs, binaries and full image sequence private.

The local project root for this campaign is `~/coo-verification/first-ten-hours`. From its `source` worktree use `bash ../build NewLabel`, then `PLAY=NewLabel; source ../env; zsh ../bridge/launch.sh` in a persistent shell. In a second shell with the same PLAY and env, `bash ../bridge/keys.sh 'shot first'` captures the window. Use a new label for each build. For independent runs archive only the campaign directory while the player is closed. The private launcher waits for its child, redirects its log and allows a smaller viewport. The batch editor and player both use the repository HID workaround. The input driver is build-only. Nothing is installed in the owner's project.

Evidence means actual rendered play unless a different method is specified. A key entered through Unity Input System is not an OS key. Decisions during ordinary play use the rendered screens. The saved header, input timestamps and post-action state receipts identify seeds, costs and outcomes. Reports of enjoyment are design judgments by an informed agent.
