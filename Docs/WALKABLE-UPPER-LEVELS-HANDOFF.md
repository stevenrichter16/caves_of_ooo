# Caves of Ooo · Walkable upper levels across every biome

**Handoff · December 20, 2026, Chicago time**

Project `/Users/steven/caves-of-ooo` · branch `main` · seed 65 for the address review

[Current sites](#where-the-work-stopped) · [Replay the comparison](#resume-the-isolated-comparison) · [Coverage](#whole-world-coverage) · [Design rules](#stevens-design-rules) · [Implementation and release](#implementation-and-acceptance)

**Start with Turnrow.** Compare the newly built ground art against the saved views at **(12,4), (8,5) and (9,5)** in the Spread. Once the ground reads correctly, implement and playtest the raised routes. Continue through every variation in every biome. The goal is a useful second walking surface within the same map, with reasons to spend time on both levels.

The last verified release is **[Pollen](Verification/WorldVisualPass/Pollen/README.md)**, commit `e3cd854c3` on local and remote main. [Watch the four working routes](Verification/WorldVisualPass/Pollen/Pollen.mp4) and [the viper following the player up and back down](Verification/WorldVisualPass/Pollen/Pursuit.gif). Turnrow is local work in progress. No Turnrow platform, public build or coverage credit yet.

**The 30-minute automation is paused.** Steven paused **Walkable Upper Levels · Spread review** (`caves-of-ooo-machine-foundations`) for this handoff. It remains attached to the original thread. Continue manually in the new session. Leave it paused unless Steven asks to resume it. If he requests a transfer, move the existing task and verify one active owner. Check the latest ledger, branch, files, player and clone before working. A later verified ledger entry supersedes this snapshot.

**This commit contains only the handoff.** Resume in the existing Mac workspace to use the uncommitted Turnrow art, private test player and evidence. A fresh checkout contains Pollen and this guide. The private `MacTurnrow/before.sh` release check expects the old Pollen revision. Before packaging, verify the intervening changes and update the expected revision in that local check to the reviewed base. Keep the remote and file checks intact.

## Where the work stopped

The private survey and baseline player run are complete. The updated ground build passed 58 Edit Mode checks, built with four warnings and no errors, and passed the 179 JSON asset checks. **It has not yet been inspected in play.** The completed comparison and both levels of walking evidence are still owed.

World addresses below use a northwest origin. Positions in the other columns are local cells on the 80 × 25 map. These are observations from the populated seed 65 maps. Select layouts by real terrain and occupants in production.

| World address and variation | Preserve on the current map | Design lead to try |
|---|---|---|
| **(12,4)** · FieldStrips · BrokenEnclosures · LastGleanings | Sole ripe row (18,16), river shrine (4,16), bog, copper run, eastern brine, crate (61,10), haul barrel (54,23), grazer and scrabbler | Try a working bakehouse reachable from the harvest. Test carrying the original sheaf up to a usable oven. Consider a separate water or orchard bank only if it serves another job and leaves access to the shrine. |
| **(8,5)** · Hedgerow · BrokenEnclosures · WaysideKitchen | Cook (61,9), oven (61,7), chair and bed (60–61,11), cave descent (59,13), crate (38,9), road, vipers and shelter walls | Try a provision garden west of the cook with a crossing over the busy lane. Keep the cave mouth visible and accessible from the low road. Test bringing food to the original oven and walking to the cave and back. |
| **(9,5)** · FieldStrips · OffsetLanes · LastGleanings | Ripe rows (10,19), (17,17), (45,4), sack (17,14), strongbox (20,7), brine, pipe, grazing and wildlife | Try a loading floor or grain store that makes a useful route between the two work areas. Preserve the low way to the sack, box and all food reserved for the grazer. |

These are proposals. Compare alternatives in the live map. Keep the finite gleanings and any encounter or quest receipts intact. Do not add duplicate harvest rewards to make a placement pass a test. After this group revisit the existing single rises at **(10,5), (11,5), (12,5)**, then work through the next pending group. Review the Old Road arch at **(8,7)** separately. Reserve **(9,14)** west of Tally for the concurrent [Concord / Market Landing work](DesignLab/ConcordWest/README.md).

## Resume the isolated comparison

Use the Mac paths below. Only the primary Editor and its import workers were open at handoff. **Never drive the primary Editor.** Use Unity MCP only if its selected instance is confirmed to be the isolated clone. Otherwise use the isolated batch workflow. Run one Unity operation at a time. Keep the real save, settings, backups and personal game untouched.

```bash
cd /Users/steven/caves-of-ooo
D=/Users/steven/coo-verification/runs/SoddenShale20261217
H="$D/MacTurnrow"
C=/Users/steven/coo-verification/clone4
git status --short --branch | head -30
git diff --cached --stat
git log -3 --oneline
ps -Axo pid,command | grep -E '[U]nity.app/Contents/MacOS/Unity |[E]astbank Glass'
python3 "$H/audit.py"
python3 "$H/audittest.py"
```

At the checkpoint, the index was empty. The main working tree contained thousands of unrelated changes. The clone had exactly two source differences from the index, both listed below, and zero test differences. The seven pre-existing clone edits were backed up to `$H/original` and temporarily removed from the test build. Keep those backups. **Do not rerun `plan.py`, `prepare.py` or `ground.py` over this state.** Reconcile any unexpected differences before writing. The existing private driver was extended only for the three survey and arrival addresses.

| Pending file | What changed and how to isolate it |
|---|---|
| [PeatWorksPalette.Field.cs](../Assets/Scripts/Presentation/Rendering/PeatWorksPalette.Field.cs) | Full field ponds now have shallow edges and short reflections. Check brine and bog joins, small pools, daylight and dusk. Receding, damp and empty frames still use the prior materials. This file is in `$H/code`. |
| [PeatWorksRelief.Field.cs](../Assets/Scripts/Presentation/Rendering/PeatWorksRelief.Field.cs) | Two hunks admit the existing bread oven art for an approved Hedgerow oven. The main file also contains another team's `MarketLandingTile` change. Use `$H/field.cs` and `$H/ground.patch` for the clean candidate. Never sync or stage the entire mixed file. |

The reusable player is `$D/archGame/GroundRecipeEvidence.app` (Eastbank Glass). The current build log is `trnrLowBuild-build.log`. Check nobody has replaced the app since that build. The three maps and object positions are in `$H/mapGround`. The original foreground frames, counters and input script are in `$D/trnrBefore`. Preserve `rotbedOriginSave`, `trnrProtectedSave` and `trnrLegacySave`. The last one has visited all three flat locations and returned to (12,4), cell (33,12), tick 39700.

After checking ownership, an unlocked display, no clone lock, no active private player and the current private save, replay the **single** recorded comparison sequence. It starts from the private origin save, stages daylight at tick 39660 and saves in the isolated player. Archive any newer private progress first. Use a fresh run name if `trnrLow` already exists.

```bash
route=$(grep '^canvas 1440 900;wait \.75;basinclock 1 66 60;' "$D/trnrBefore/played.txt")
test -n "$route" && test ! -e "$C/Temp/UnityLockfile" && test ! -e "$D/trnrLow" &&
  bash "$H/start.sh" trnrLow rotbedOriginSave "$route"
```

Check the foreground player, `state.txt`, `controls.txt`, `transfers.txt` and numbered `done.N` signal. Compare **salt**, **shrine**, **sack**, **path** and **cook** PNGs side by side. Verify the oven, uninterrupted water, low shore, gear outlines, fog and readable ground at normal zoom. Check the centered **edge**, **middle** and **bends** views as well. After inspection, finish that specific player and confirm it has exited before the next build.

```bash
python3 "$H/comp.py" Before/edge:Low/edge Before/middle:Low/middle Before/bends:Low/bends
python3 "$H/metrics.py" Before Low
bash "$H/walk.sh" finish trnrLow
```

The comparison normalizes fresh IDs and covers visible rows only. Use `$H/compare.py` for exact same-save checks. Never name a screenshot or survey `done`, rewind `basinclock`, invoke `grain` after death, or rerun old board, ammo or loadout fixtures. Use new run tags for each test, build and player. Keep private scripts out of the repo.

## Whole-world coverage

Read [CLAUDE.md](../CLAUDE.md), the [building and terrain handoff](BUILDING-SPRITE-HANDOFF.md) before making sprites, the [height rules](WALKABLE-UPPER-LEVELS.md), [visual ledger](WORLD-VISUAL-PASS.md), [31 surface types](DesignLab/BiomeLayouts/CHUNK-TYPES.md), [biome layouts](DesignLab/BIOME-LAYOUTS.md) and [lore](../Lore/README.md). Check the actual zone builders and named-site overrides. The [seed 65 address review](Verification/WorldVisualPass/Wayside/AddressReview.md) is the working checklist.

| Biome | Reviewed / total in the five-biome audit | Formations and priorities |
|---|---:|---|
| Grovelands | 43 / 43 | Tendril Fen, Fruiting Wall, Grove, Composting Field. Retain the verified results. Keep the **Gilled Bracket-Shelf removed** and preserve its source art. [Seeps](DesignLab/GROVELANDS-SEEPS.md) are ideas only. |
| Spread | 26 / 142 | Hedgerow, Field Strips, Old Road, Flower Meadow, Fallow, River Meadow. Finish the next three, revisit early isolated rises, then continue by address. |
| Sodden | 0 / 63 | Open Mire, Peat Cuts, Reed Maze, Drowned Copse, Causeway, Bog Face. Recheck dry approaches, stilt work, rope spans and underpasses. Keep the rectangular Peat Works pools. |
| Beating | 0 / 107 | Salt Pan, Ruin Field, Dune Belt, Caravan Road, Wind Barrens, Brine Lens. Retain protected crust, heat rules and nearly straight sand ledges with subtle one-pixel variation. |
| Stump | 0 / 22 | Cascade Gorge, Grainfield, Buttress Ridge, Summit Scrub, Rim Forest. Check water destinations and keep the connected east Grainfield brine fix. |
| Overwrit | Separate 23-address review | Green, Dry and Pilgrimage rims were compared at all 11 rim addresses. Keep the 11 Blank addresses quiet and flat. Protect the Unsaying at (2,11), the gathering and through road. |

**69 of 377 reviewed, 308 pending** in the five-biome audit. Zero in this column means a full review is pending. Many sites already have working height. All 31 types have been sampled. The earlier 112/400 visits and 434 locally traversable stair pairs measure other things. Keep the original inventory geometry columns intact. Update the **Ground** and **Play** columns separately with evidence, and update the visual ledger and height notes after each pass. Include named towns, mouths, edges, bypassed builders and relevant cave connections. Flag intentional protected flats and failed fits separately. Check more seeds and alternate variations even when seed 65 passes.

## Steven's design rules

- **One extra walkable height.** Ground and +1 share a map. Solid hills can have a one-cell side transition. Spans allow independent traffic beneath. Multiple rises are welcome, with ground between separate ones and their own routes. Houses, walls and infrastructure may rise visually above +1. Never give the player a walkable +2, upper storey, wall cap or roof.
- **A reason to climb.** For each rise, identify the user, action and choice that flattening would remove. Combine real harvesting, storage, trade, rest, work, cover, supplies, movement, wildlife or environmental flow where appropriate. Keep the low floor useful. A crate alone is insufficient. Prove creature benefits with real AI. Preserve quiet space and active sites.
- **Design for the place.** Check live ground graphics first. Fix and verify outdated art before adding height. Large banks, fields, cliffs, workshops or redesigned chunks are welcome. Avoid repeated islands and copied Willowbank layouts. Vary the routes, sightlines and local activities. Every path needs a real destination or exit. Avoid stray ends, square loops and ladder patterns.
- **Rooms use the town and cave system.** Build connected reusable walls, individual floors or ground, separate cutaway shade panels and real doors. Enclose every intact room including corners. Only deliberate ruins can have breaches. Let the plan, materials, fixtures and interior work explain the building. No one-piece building or wall, sliced façade, peaked storefront or gable sign. [BuildingBlocks.Room](../Assets/Scripts/Gameplay/World/Map/BuildingBlocks.cs) is the starting point.
- **Make height readable.** Use thin soft far and side slopes, slight shadow at the base of raised faces, recessed front stairs with distinct treads, flush side landings, grounded feet and contact shadows. Check players and creatures ascending and descending left, right and front. Inspect the row behind each lip for hidden objects. Preserve canopy occlusion, night eyes, fast blinks, damage states, seasonal lighting, rain and fog.
- **Protect visibility.** Show thin silhouettes only on visible non-player actors, actual containers and equippable gear within two cells, including diagonals and underfoot. One mark per pile. Keep Look and aiming cursors separate. Avoid badges, letters, black backings and any clue about hidden cells. Keep the Woven Doll at (1,6) protected.
- **Liquids can occupy the upper floor.** Keep flat pools level on all sides. Spill only real supply over a lip into a body below. Animate the approach, fall, impact and spreading ripples. Transfer on game time only. Test depletion, ice, visibility, reload and absence of liquid on the foundation. See [Willowbank](Verification/WorldVisualPass/Willowbank/README.md) and [Sprayfall](Verification/WorldVisualPass/Sprayfall/README.md).

Use the four original pictures under `$D/UpperLevelRefs` and two concepts per formation at `/Users/steven/.codex/generated_images/01a28b19-673c-70b1-bf34-92c9893b1589/UpperAtlas`. Turnrow uses 01A/B and 02A/B. Label concepts and staging clearly. Actual player frames establish visual acceptance.

## Implementation and acceptance

1. **Generate once on new visits.** Start at [OverworldZoneManager](../Assets/Scripts/Gameplay/World/Map/OverworldZoneManager.cs) and [Zone.Bridleway](../Assets/Scripts/Gameplay/World/Map/Zone.Bridleway.cs). Allow earlier fits first. The LastGleanings branch returns after Haywater, and the WaysideKitchen branch can return early. Ensure a new fallback is actually reached when there is no prior layout. See [Haywater](../Assets/Scripts/Gameplay/World/Map/Zone.Haywater.cs) and [Pollen](../Assets/Scripts/Gameplay/World/Map/Zone.Pollen.cs). Protect visited worlds, encounters, exits, residents, water, reserved cells and original object identity.
2. **Validate the finished site.** Use [UpperLevelLayout](../Assets/Scripts/Gameplay/World/Map/UpperLevelLayout.cs), [Zone.UpperLevel](../Assets/Scripts/Gameplay/World/Map/Zone.UpperLevel.cs) and [CheckSpreadWalk / CheckLandings](../Assets/Scripts/Gameplay/World/Map/Zone.Thornstep.cs). Compare dry reach before and after. Check every usable upper component, all approaches, landings, interiors, doors, fixtures, low exits, center and descents after population. Require normal two-way movement without gear, attacks, jumps or relocation. Roll back failed placements. Give each component an independent return and guard the last route.
3. **Protect and restore.** Register a stable layout marker and restore access via [Zone.GrainBank](../Assets/Scripts/Gameplay/World/Map/Zone.GrainBank.cs). Reserve approaches including any turns. Keep floors independent for targeting, AI, combat, storage, light, shade and interaction. Test temporary blockers, permanent placement attempts, support loss, broken components, return visits and Continue. Preserve older saves and avoid replenishing stock.
4. **Prove the work.** Start with [PollenTests](../Assets/Tests/EditMode/Gameplay/World/PollenTests.cs), [GleanbankTests](../Assets/Tests/EditMode/Gameplay/World/GleanbankTests.cs) and [BridlewayTests](../Assets/Tests/EditMode/Gameplay/World/BridlewayTests.cs). Sweep seeds 1, 17, 64, 65 and 777. Count candidate, previously served, new and skipped sites. Preserve prior tests for older layouts. Play both routes, perform a real action on each floor, test combat, save upstairs, quit and Continue. Compare a pre-change save too.
5. **Measure and show.** Compare the same camera, weather, time and zoom. Record idle, local change, movement, UI return, entry, fog uploads, writes, timing and cleanup. Pollen saw about 8 ms extra on the first meadow render, 2,000 checks per step and zero idle redraws. Recheck entry cost. The existing ComputeBuffer exit warning remains. Save matched stills, short phone-readable gameplay footage and a README under `Docs/Verification/WorldVisualPass/<pass>/`. Show actual results inline, including limitations.
6. **Release only verified work.** Review exact hunks, main and remote before committing. No broad staging, resets or mixed sync. Preserve Preview, Market Landing and all other drafts. The local Turnrow release scripts are adapted templates with assumptions about test tags, commit, paths, slots and symbols. Inspect them before use. Push only owned work to main and verify the remote hash. End each implementation session with a clickable, verified universal Mac app.
7. **Keep the Mac safe.** Maximum five builds including protected M3c and the reusable test player. Check `$D/FieldMac/next-slot.py preview`, the protected-slot override, running processes, open files and other teams first. At handoff Dec 20 is protected, Pollen is current and Lamplight is the next eligible retirement only if all three Desktop slots remain occupied and it is idle. Fill a free slot without deleting a build. Never recreate Steam Deck builds. Verify signature, both architectures, resources and absence of the harness. Restore the seven unrelated clone edits from the verified backup after packaging, checking current contents first. Remove only your own obsolete temporary copies and raw frames after verifying the saved proof.

Keep the separate overnight shift, seasonal development, housing and other gameplay queues on hold. Preserve the later craftable mire boat plan. Update the existing task's continuation after each verified pass with the commit, proof, remaining gaps and exact next addresses.
