# The dispatch yard south of Gleaners

A traveler who has cleared the service entrance should be able to walk through it, return later, and still recognize what they changed. The alternative of leaving a heavy beam intact should remain useful without a tool.

## Why the site disappeared

Walking south from Gleaners in world 64 reached ordinary ground. The old behavior also failed on a controlled open site. In a factory comparison the intact beam prevented placement, while taking its harvest Part away allowed placement. The generation rule still prohibited a Part that ordinary fallen beams now use to supply wood.

The builder now shares the read-only physical and yield checks used by the live action. Fresh placement requires one unspent owner with a guaranteed two timber. Weight, strength threshold, solidity, hauling rules, entrance geometry, finite stock, guard budget, staged changes and final checks remain in force. Tools, ownership, dragging, reservations and fire are still considered at use. The yard does not force a result or reroll any visited zone.

## Two trips from one save

Fixed seed 64 in the isolated Apple M5 Mac player. GameBootstrap supplied the terrain, actors, loot and starting equipment. Ordinary keyboard input, with a test driver to capture screens, read state and restore private saves. No injected gear or preplaced yard. Movement steering used coordinates from the isolated saves. These are controlled comparisons, not a blind discoverability study.

- From Gleaners at (40,24), tick 130, one step south reached (40,0), tick 140, on both builds. The first build did not place the site. Continuing its already visited version in the updated player preserved that outcome. Continuing the earlier approach and taking the same step generated the yard.
- Traveling light, the traveler reached (62,16) at tick 360. Haul was available. Cutting showed the missing hatchet. Backing out kept the tick.
- From the same original border save the traveler went four cells north, collected a dropped hatchet from the marlback remains at (40,20) and returned south. The beam at (63,16) offered both actions. We branched from this shared state at tick 450.
- After canceling a free preview, cutting gave exactly two timber at tick 460. A new process loaded that state. The traveler walked into (63,16) at tick 470 with both timber.
- Hauling took the same beam to (61,16). Its menu explained that it had to be released before cutting. On the first trip we expected to step into (63,16), but a marlback had moved into the gap. The step engaged it and the traveler lost 11 HP. From the same save a second trip left the traveler at (62,16) with 40 HP and the same guard at (63,16). That arrangement and the original beam persisted through Continue at tick 497. The opening was clear of wood. It was not safe to assume it would be unoccupied.
- Both branches retained sack 5025 at (66,16) and the original opposite entrance at (69,16). Native tests checked cache contents and actual walkability. These play sessions did not collect the cache. Damage and enemy behavior may vary.

During the first playtest, examining the beam after hauling still claimed it blocked the way and repeated the wood yield. The final directions let the ordinary object explain the yield once. The other entrance suggests checking for a beam without reporting a remote change. Existing saved descriptions stay as written. The screen captures below use the revised private player.

![With no hatchet, Haul stays available and cutting explains the missing tool.](1-no-tool.png)
![The traveler can keep the beam or consume it for two timber.](2-choice.png)
![After Continue the traveler stands where the beam was. The log shows the two timber.](3-wood-open.png)
![The released beam gives handling advice without claiming it still blocks a doorway.](4-parked.png)
![The intact beam lies west of the traveler. A marlback now occupies the cleared doorway.](5-whole-open.png)

## Checks and limits

- The original 30 failures among 108 checks included all three southern failures previously reported in the sleep work. Two smaller comparisons reproduced a beam without its ordinary yield escaping validation and stale text after moving it.
- The census kept world 1's refusal. Worlds 64 and 1729 admitted the yard with six and two creatures respectively, the same counts as before placement, and preserved stock. The eastern comparison still placed in all three worlds.
- The extended run passed 1,345 of 1,348 on the final runtime, including all 751 earlier cases and all 552 focused yard and related checks. Three separate terrain assertions assumed that all harvest sources were food. The only subsequent change was to require the exact unspent three-timber Part on each ordinary tree and no harvest from any other terrain owner. Both sides of a rejected repeat build check the same Parts, and field crops and creatures remain excluded. All 202 cases in the overlapping rerun passed, including those three. There are 1,348 distinct passing cases across both runs, not a full regression.
- An isolated copy of the current traveler loaded and saved at tick 24,337 in Overworld.16.2.0, (73,8), 11/43 HP. The comparison matched 705 drams, 32 direct inventory records and the three recorded item effects. The original four file hashes matched before and after.
- Independent design and source review covered exact Part ownership and the three terrain directions. Independent gameplay review confirmed the occupied doorway and the limits of the comparison.
- No new public package, save migration, full regression or Intel run. The private development harness and trial seed are excluded from the repository. Local logs, test reports, menus and matched private snapshots are under `~/coo-verification/runs/CombatYard20261216`.

The useful general check is to try both keeping and consuming a movable object, then read it again after it has left its original cell. A new capability should not disqualify an otherwise suitable object from another system.
