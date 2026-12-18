# Caves of Ooo · New session handoff

**December 18, 2026, 3:38 pm Chicago time** · Project `/Users/steven/caves-of-ooo` · Branch `main`

**Start with the Spread’s Hedgerow chunks.** Steven wants distinct layouts *within* each biome and chunk type. The next two designs are [the shared gate and the long corner](DesignLab/BiomeLayouts/spread-hedges.png). Both are proposals. No Hedgerow implementation or playtest is claimed yet.

## Take over safely

- The existing Codex task **Caves of Ooo biome layouts and graphics** (`caves-of-ooo-machine-foundations`) was active every 30 minutes in the previous chat at handoff. This document does not transfer it. Check the live schedule, current branch, recent commits, working changes and running players or tests first. If taking over development, coordinate a single owner. Move the existing schedule when authorized and verify the target chat. Avoid duplicate tasks or overlapping sessions.
- Start with the latest entry in [the visual ledger](WORLD-VISUAL-PASS.md), the [coverage table](DesignLab/BiomeLayouts/CHUNK-TYPES.md) and [the Spread designs](DesignLab/BIOME-LAYOUTS.md). Later verified work takes priority over this snapshot. Read applicable [project guidance](../CLAUDE.md) and [lore](../Lore/README.md). Steven explicitly resumed graphics in December. Older machine handoffs predate that decision.
- Steven is starting fresh to reduce usage. Skip the prior transcript. Read relevant sections, batch checks, filter logs to failures and totals, and reuse earlier evidence. Keep updates short. No model or cadence change was requested.

## What shipped

**Fieldways** was built from `35fff2ccf`, verified on remote `main`. The [Mac app](/Users/steven/Desktop/Caves%20of%20Ooo%20-%20Fieldways.app) passed signature, Apple Silicon, Intel and save identity checks. Play was in the isolated player. The personal save was never used for testing.

- **5 of 31 surface types** have an initial generation pass. Tendril Fen, Fruiting Wall, Spring Grove, Composting Field and Field Strips. Named sites including Cinderhold and Morrowfast are tracked separately. The seed 65 survey covered 27 of 400 addresses, including 24 of 43 Grovelands addresses. A visit is not a completed redesign.
- [Field Strips evidence and pictures](Verification/WorldVisualPass/FieldStrips/README.md) show a loading lane at (12,7), two farmyards at (7,10) and a fork at (7,13). Fresh layouts use real border crossings. All seven ripe positions stayed put. Wet patches avoid crops. Terrain generation no longer changes the species roll when a pool stops early.
- 403 selected Unity tests passed, including checks on 172 plans across six seeds. The player harvested under attack and opened a crate from two sides. Continue retained the cut row, injury and snake. A pre-change field also matched after reload. The scrabbler fight was on an intermediate build.
- **Open performance issue.** No idle redraw or movement fog upload in the matched samples. Movement still checked 2,000 cells and rose from 4.37 to 5.05 ms east and 3.56 to 4.09 ms west per paint. Profile before adding more work. A pre-existing ComputeBuffer warning appears on exit. No long memory test yet.

## Next playable change

1. Confirm seed 65 assignments and special sites before editing. Capture the old views at (7,9) and (9,7). At the shared gate, two enclosures should have a short way through and a southern escape around the back. At the long corner, an open northern trail should let the player pass a partly concealed working yard. Check sightlines from both directions.
2. Follow [OverworldZoneManager](../Assets/Scripts/Gameplay/World/Map/OverworldZoneManager.cs) into [SpreadCompositionPlan](../Assets/Scripts/Gameplay/World/Generation/SpreadCompositionPlan.cs) and its builder. Editing the older SpreadFormationBuilder alone can miss live generation. Use [SpreadFieldLayout](../Assets/Scripts/Gameplay/World/Generation/SpreadFieldLayout.cs) and [its tests](../Assets/Tests/EditMode/Gameplay/World/SpreadFieldLayoutTests.cs) as examples. Opt in only on fresh, eligible chunks. Preserve visits, crossings, ownership, yields, source records, Posy, Nella at (11,8), the opening kitchen at (12,11) and Woven Doll at (1,6).
3. Test connectivity, alternate approaches, crop and supply access and protected sites across seeds. In foreground play, walk both routes, encounter a pursuer, use a real object, save and Continue. Compare matched cameras and lighting. Check idle, movement, a local change, menu return, fog and zone transitions. Show a few before/after stills and a short loop inline. Label any staged conditions. Desktop is the game target. Use a ChatGPT Site for any web gallery.

**Design standard.** Give each place a memorable landmark, related objects, distinct activity areas, combat cover, exits and breathing room. Let the arrangement tell a story. Use original connected pixel art. Preserve the flat edges of rectangular pools, gently stepped Beating ledges, rain, fog and faint nearby silhouettes only on actors, containers and equippable gear. Avoid black backings, letter fallbacks, visible seams and clues through fog.

## Local verification and delivery

- Use [clone verification](../Tools/CloneVerification/README.md) in isolated `clone4`, one Unity operation at a time. Leave the primary Editor and personal profiles alone. The working tree had 6,713 unrelated entries and an empty index before this note. Never reset, clean, broadly stage or ship local drafts.
- Local evidence root `D=/Users/steven/coo-verification/runs/SoddenShale20261217`. See `parcelsMedia/hedge.py`, `fieldsSuite.xml`, `fieldsNow`, `fieldsCut`, `fieldsAfter`, `fieldsYard` and `fieldsLegacy`. Reuse `archGame` with `townMedia/lib.sh`. Extend only needed study addresses. Confirm the numbered completion file and process exit. Avoid naming a survey `done`. Preserve `grain-hold` and `grain-season-wip.tar`. Review `sync.sh` for draft exclusions. Avoid `drop-sync.sh`.
- Update the ledger, evidence, coverage and task continuation. Stage only owned paths including required Unity metadata, check the diff, integrate safely, push main and verify the remote hash.
- **Every completed development session ends with a new clickable Mac app. Five builds maximum.** Three Desktop releases plus protected M3c and the reused test player fill the five slots. At handoff the Desktop order was Stillness, Canopy, Fieldways. Before building, use `python3 "$D/FieldMac/next-slot.py" preview` and verify current files and running apps. Retire only the verified oldest eligible release by exact name before adding one. If a slot is already open, use it. Never repeat bulk cleanup. Preserve source, saves, evidence, active apps, M3c and Steam Deck builds. Adapt `$D/MacFieldways` to a fresh name and commit, check the isolated release against that commit, verify the package, then use the helper’s `record` and `preview` modes. Send a clickable absolute app link.

**Parked work.** Seasonal gameplay, housing, pacing and the separate overnight shift stay on hold. See [seasonal notes](SEASONAL-WORLD.md) and [housing notes](HOME-BASE-IMPLEMENTATION.md). Preserve the [craftable mire boat request](WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md) for after graphics and seasons.
