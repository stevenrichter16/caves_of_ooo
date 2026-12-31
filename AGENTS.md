# Caves of Ooo

For biome work, read **Sprites and animations** and the complete section for the assigned region, **The Beating** or **The Sodden**. If the supplied instructions stop early, open this file in the worktree and read through the end of that region's section.

## Sprites and animations

Before creating, modifying or reviewing any sprite or animation, read and apply [Sprite and animation standards](Docs/SPRITE-AND-ANIMATION-STANDARDS.md). This covers artwork, sheets, generators, import settings and code that affects appearance or movement across characters, terrain, UI, combat, effects and ambient motion.

Start by naming what the player must recognize at normal gameplay zoom. Use the full design process for new work and the focused process for corrections. Preserve approved art and motion outside the requested change. Review recognition and actual gameplay separately, then report the evidence and any unverified cases. Apply these standards without waiting for the user to repeat the prompts.

Consult the [artistic decision library](Docs/ARTISTIC-DECISION-LIBRARY.md) for prior approvals and preferences. For autonomous art passes, follow the [director's workflow](Docs/AUTONOMOUS-ART-DIRECTOR.md). Resume the [production backlog](Docs/ART-PRODUCTION-BACKLOG.md) for the wildlife campaign. When assigned a biome, use that biome's scope and evidence instead. Only the user can approve a candidate.

## Desert visual overhaul · The Beating

**Match the care of the Grovelands and give The Beating its own beauty.** In the forest the player looks for an opening in the canopy. Here, after a long crossing in raw sun, a strip of dark cloth should feel like relief.

At normal zoom the player must immediately find the gold hood, nearby threats, the next traversable cell and the way up or around a rise. Then they should see what makes this place memorable. A second look should reveal who passed through, what the wind uncovered or what might be worth coming back for.

### Choose the scope first

- **Regional overhaul.** Use the full process below. Work autonomously through the six formations, their boundaries and the named sites affected by shared changes. Use the director's review process with a desert work list. Keep wildlife assets, reports and queue positions separate.
- **Focused correction.** Reproduce the defect, make the smallest effective change and replay the matched shot and adjacent states. Check other users of any shared code or sheet. Expand testing in proportion to the affected area. A local edit does not require the full survey. Benchmark changes to rendering cost on the affected routes.
- **Review or study.** Return findings or labeled concepts within the requested scope. Leave production assets unchanged.

### Start a new Beating branch from remote main

Create a dedicated feature branch **from the freshly fetched `origin/main`** in a separate worktree. Local `main` may contain unrelated work or lag behind. Check `git worktree list`, `git branch --all` and available disk space first. On resume, reuse the existing Beating branch, worktree and progress record. For a new overhaul, run this from the repository root with an unused branch name and path.

```sh
git fetch origin &&
  git worktree add --quiet --no-track -b feature/beating-visual-overhaul ../caves-of-ooo-beating origin/main &&
  cd ../caves-of-ooo-beating &&
  git rev-parse HEAD origin/main
```

Verify that both commit IDs match, record that baseline and work in the new worktree. If disk space is tight, add `--no-checkout` to the worktree command above. In the new worktree run `git sparse-checkout set --cone Assets Packages ProjectSettings Tools Lore Docs/Verification/BeatingRelief Docs/Verification/FrameStudy/Forest` followed by `git checkout`. Add other reference and source directories as needed with `git sparse-checkout add`.

Preserve commits and unfinished edits. If publication is requested, push the feature branch under its own name. Merge into `main` only when explicitly requested.

### Start with the world

- The playable desert is **`BiomeType.Beating`** on the authored surface. Trace [world addresses](Assets/Scripts/Gameplay/World/Map/WorldMapAuthoring.cs) through `OverworldZoneManager.CreateBeatingPipeline`. The separate `BiomeType.Desert` and shared `DesertBuilder` reach other content. A global sand edit can change other regions.
- Read the [canon guide](Lore/10_Bible.md), [Tent-Right](Lore/Factions/07_TentRight.md), [oath of the cloth](Lore/Codex/04_TentRightOath.md) and [history of the ruins](Lore/History/03_History.md). Check them against [The Beating's composition](Docs/BEATING-COMPOSITION.md), [prior gameplay](Docs/Verification/BeatingRelief/README.md) and current owners. Older proposals and voxel studies can describe different rules. Keep the purpose of pre-Felling ruins uncertain.
- The Grovelands lessons are documented in [light](Docs/Verification/FrameStudy/Forest/Canopy/README.md), [overlap](Docs/Verification/FrameStudy/Forest/Overlap/README.md), [rarity](Docs/Verification/FrameStudy/Forest/Sparse/README.md) and [the platform correction](Docs/Verification/FrameStudy/Forest/Quiet/README.md). Study the [regional composition](Docs/GROVELANDS-COMPOSITION.md), [trail comparisons](Docs/Verification/FrameStudy/Forest/Region/README.md) and [landmark walks](Docs/Verification/FrameStudy/Forest/Region/Anchors/README.md) on the same baseline.

### Art direction to explore

**Make the missing canopy felt.** Let light cross a distance that would have been broken up by trunks. Let the wind link widely separated things. Compose three recognizable kinds of marks. Wind draws long tapering strokes and deposits material in the lee. Salt breaks into angular overlapping plates and keeps an old waterline. Human hands leave straight cuts, knots, patched indigo cloth and paired wheel wear. Let one interrupt another, as when a drift swallows half an old street. Test the distinctions with color removed.

**Pursue a moment of wonder that could only happen here.** Ask what a traveler would describe from memory tomorrow. Explore at least one ambitious idea of your own before settling on a direction. You can create new sprites, material variations, lighting and ambient motion. Replace any example below when a stronger idea survives playtesting. Ground it in local history, ecology or work. Keep speculative lore and proposed mechanics separate from shipped behavior.

Try a colossal ribbed impression across a salt pan, half erased by dunes. From one bank it looks like a fossil. Walking the rim reveals the spacing of an ancient colonnade. Leave its origin unresolved. Or let a gust clear for a few seconds so scattered fragments of a buried street read as one structure. Use existing visible masonry and the passing dust to stage the reveal. Keep the floor, collision and sight unchanged.

Let small details answer the large ones. Salt can retain the weave of a vanished windbreak. A [rare shower](Docs/Verification/SeasonalWorld/DesertBloom/README.md) can bring several real saltbriars into flower together. Honor Tent-Right's restraint with bodily horror. Save intense color and movement for things that matter.

**Design for a reveal in motion.** Try these as separate studies. Leave room between such moments.

- **On the climb**, a thin stream of sand skims the near lip and breaks at the actual cut. The far cloth comes into view, taut at the pegs and moving at one frayed corner. Under it the traveler is still legible in cool shade. Check that the route reads with the cloth destroyed, in calm weather and from the opposite approach.
- **On the night crossing**, let a broken silver line briefly join up along the windward edge of a brine pool as the ripples align. Keep the far bank still. Anchor the reflection to visible liquid so the smallest change in shore shape breaks the line. A traveler should be able to pick out the dry neck even at the darkest point of the cycle.

### Review the experience before dissecting the art

Choose the feeling each stretch should evoke. A vast pan can inspire awe or isolation. Danger might make the player hesitate at a gap. Discovery might draw them off the road. Real shelter should bring relief. Leave quiet stretches between those moments.

1. Show a fresh viewer the unlabeled walk at normal speed, in color, with ordinary fog, HUD and sound. Withhold the intended feeling. Ask “What drew you onward? Where would you stop or turn back? What image stayed with you?” Record the answer and the moment that prompted it. Check whether the place they chose for shelter actually protects them.
2. Separately hide names, mute decorative particles and compare three normal-size views in grayscale. Can the viewer distinguish the places, trace the route and tell what shaped the ground? Preserve essential hazard cues.
3. If the walk is clear but forgettable, change the framing, scale or timing of the reveal. If the memorable moment misdirects play, fix the misleading cue. Repeat the same walk. Label informed critique and self-review honestly when a fresh viewer is unavailable.

### Compose at three scales

1. **Region.** Survey adjacent chunks together. Sketch a sequence of exposure, enclosure, release and discovery. Vary how far the eye can travel, which side carries the weight and when the next landmark appears. Keep long quiet reaches. The forest spaced out its largest trees and left some clearings pathless. Here a single uninterrupted pan can be the most dramatic frame. Preserve formation weights and avoid repeating the same silhouette or route next door.
2. **Chunk.** Block out the 80×25 floor in large light and dark masses before detailed tiles. Give a busy site one dominant shape, a quieter counterweight and room for the player. Group small things near their cause. Leave gaps between groups. Frame a reveal with a cropped foreground edge, a clear middle distance for play and a quieter far edge. Look for tangencies, evenly scattered noise, repeated stamps and accidental arrows or doorways.
3. **Walk.** Keep reciprocal three-cell dry approaches and clear landings. Separate access from visible wear. A caravan road needs a continuous line and passing bay. Elsewhere try a narrow trace fading into sand, a short local turn, a fork near work or an open stretch without a visible trail. Avoid drawing every entrance to the center. Join shared edges deterministically from either side.

**Vary the composition within each formation.** Compare at least two structurally different approaches per formation at the same zoom on comparable walks. Try a long dune crossing with the cloth visible early and a tight bend where it appears late. Let one ruin frame an axial vista and another open sideways into an unexpected court. Change the distribution of open space, sightlines, direction of travel and reveal timing. Recoloring, mirroring or reseeding the props leaves the same layout. Keep successful alternatives in the regional mix. Survey neighboring frames together for repetition.

**Scout one continuous journey.** The [seed 65 inventory](Docs/Verification/WorldVisualPass/Wayside/AddressReview.md#beating) sampled each address independently. Try the following sequence in one Unity save from `Overworld.19.12.0`, south twice, then west three times. Walk back and try off-center crossings. The reserved approaches are only some of the possible entries. Log actual departure, arrival and return cells so [fallback landings](Assets/Scripts/Gameplay/World/ZoneTransitionSystem.cs) cannot hide a bad seam. The links below show prior examples. Upper layouts in `Assets/Scripts/Gameplay/World/Map/Zone.*.cs` are conditional.

| Formation and world cell | What should carry the view | Route and state to preserve |
| --- | --- | --- |
| [Ruin Field](Docs/Verification/WorldVisualPass/Portico/README.md) · 19,12 | An old street glimpsed through broken courts. Frame the opening with surviving masonry. | `Portico` vaults, doorways, roofless rooms and a destroyed wall becoming rubble. |
| [Caravan Road](Docs/Verification/WorldVisualPass/Waystation/README.md) · 19,13 | Packed wheel lanes widen beside a working place. A red sail marks the water court. | `Waystation`, passing bay, well approach and signs. Keep the dry freight court distinct. |
| [Dune Belt](Docs/Verification/WorldVisualPass/Windward/README.md) · 19,14 | Offset crests and broad saddles. Lead the eye through a break between ridges. | `DunePass`, lateral and front cuts, low bypass and breakable shade cloth. |
| [Salt Pan](Docs/Verification/WorldVisualPass/Saltwind/README.md) · 18,14 | Broad unequal fields of pale crust. A few vertical crystal edges break the stillness. | `SaltShelf` work faces. A spent socket must differ from a harvestable `PaleSaltVein`. |
| [Wind Barrens](Docs/Verification/WorldVisualPass/Firebreak/README.md) · 17,14 | Rock groups interrupt a long wind direction. Brush collects behind them. | `Firebreak` and open crossings. Keep a burning stand distinct from sunlit straw. |
| [Brine Lens](Docs/Verification/WorldVisualPass/Strandline/README.md) · 16,14 | Three unequal pools, chalk margins and a dry band between them. | `Strandline`, live waterline and finite deposits. Keep the bank readable under actors. |

Compare the flat pan at 1,14, the twin dune approaches at 0,14 and the crowded road at 14,14. At **17,13** the Brine Lens stays flat. Check the [High Sun plate](Docs/Verification/SeasonalWorld/BrineLens/README.md) at local (40,14) wet, lifted, peeled and spent. This is brine crust. Harvesting it neither yields Pale Salt nor drains the pool. Try another seed and inspect the region's quietest and busiest outliers before generalizing.

### Decide whether a view needs another landmark

After terrain, upper routes, actors, finds and hazards are placed, walk from each entrance toward a reachable dry focal point. Compare a route following the intended approach with an independently chosen shortest reversible ground route. Sample forward sight in screen proportions with a private visibility buffer. Count consecutive positions without a useful bearing. Check a wider view and the edge-clamped camera. A pool, opening, shadow boundary or surviving arcade may already do the job.

The forest pilot looked for gaps of 10 steps on both walks and 8 in a wider view, then required four consecutive sightings and at least five steps of improvement in each comparison. Recalibrate for desert distances. Exempt intentional solitude. Prefer zero additions. For a genuine gap, try promoting **one existing object** with a distinct outline, room around its foot and a clear approach. Compare against an unchanged quiet site and a crowded site. Drop it if the walk reads as well without it.

Explain why a landmark belongs there. Record possible helpful, neutral or dangerous uses separately from implemented behavior. The forest Bell Tree signals a real nearby hostile mosshulk without giving its location away. Here [scorpion prints](Docs/Verification/SeasonalWorld/SandTracks/README.md) already tell a different story. They record a past departure, direction and age. Never fake them in ground texture or imply the creature is still there. Keep Look, Examine, the visible cue and its disappearance tied to the same state.

### Draw the playable shapes

- Work in **Flat16x24** with the existing player, equipment, camera, HUD and gameplay. Follow the [playable greybox and ImageGen process](Docs/LIVE-16X24-ART-DIRECTION.md#required-production-pipeline-and-agent-handoff). Use real game captures to study compositions. Extract a parts list with blueprints, footprints, pivots and states. Author editable native sprites or deterministic painters. Keep originals recoverable. A concept image is useful for direction only.
- For major new designs, sketch six structural silhouettes, develop three and refine the strongest through silhouette, three value groups and final pixel clusters. Change construction and negative space between versions. Test unlabeled at 1×, in silhouette and grayscale, beside the traveler in play. Keep square pixels, Point sampling, clean alpha, correct sprite slices and steady baselines. Preserve the current actor scale. Leave the experimental 3× creatures out.
- Design a connected landform before slicing. Show material on the **top and face**. Keep the center walkable and quiet. Grow short, fixed-size marks from edges, wear and real seams. Stretching a curving illustration across a rectangular bank failed in the Grovelands. Check identical footprints with the sides hidden, then short, long and irregular runs. Keep the [sand rim](Docs/Verification/BeatingRelief/SmallRise.png) nearly level, with square corners and wind marks independent of the lip.
- Respect **one block of elevation**. Use spacing, partial silhouettes and cast shadows for scale. Preserve [foot placement and stair motion](Docs/WALKABLE-UPPER-LEVELS.md), both landings, working tops, real spans, lower routes and alternate platform styles. A decorative arch must never advertise a false opening.
- **Test the two levels separately.** With climbing disabled in the test, reach the ground exits, focal point, lower work sites, cave approaches and foot of each stair. Restore stairs and prove a reversible route to a working position on each deposit's actual level. Verify that the player cannot mine a raised vein from below. Check access before harvest, then after removal and reload. Walk both ways across the top and below real spans. See the [Saltwind regression](Docs/Verification/WorldVisualPass/Saltwind/README.md#generation-and-verification).
- Sort tall forms by their visible foot. Reserve their backdrop so smaller silhouettes cannot grow through them. Check near and far dust, actors and props on both sides. Trim or fold overhangs at sight boundaries. Follow the player's moving feet with a local cutaway, keeping other creatures' cover intact. Respect the preferred low mint outline at the visible adjacent object's base (`NearbyInteractionCues`, reference `9d374ea53`). Ordinary open ground stays quiet.

### Light and motion

Give the eye a different reason to remember the same place at each hour. Test these directions on the same walk.

| Condition | Direction to try | Reject if |
| --- | --- | --- |
| Dawn and dusk | Raking light picks out one windward edge. Broken shadows describe distance across a court. | A stripe reads as a wall, a hole or a stair. |
| Height | Bleached bone and clay, short contact shadows, cool reflected light under real cloth. Keep headroom for facets of salt. | The hood merges with the sand, whites clip together or everything turns mustard. |
| Dark | Let pale salt hold the last contrast against ink-blue stone. Keep brine dark with a few broken reflections and warm light near actual sources. | A false glow suggests loot, the shore vanishes or bodies receive a second night tint. |
| Gust or shower | A thin moving veil breaks against disclosed obstacles. Wet sand darkens locally. Let a living bloom briefly claim the color. | A full-screen wash hides a threat, dry dust persists in rain or every plant appears ripe. |

Keep shadows attached. Give ground, raised surfaces, bodies and airborne grains a common light direction, world coordinates and presentation clock. Change the response by material. Check `BiomeColorPatcher` for site-specific grades, especially 19.14.0, before adding warmth. Gate effects on disclosed cells before blending. Never draw a hidden caster, actor or changed waterline through fog. Preserve last-seen terrain separately from live states.

**Shade is a gameplay claim.** Check [BeatingGlareSystem](Assets/Scripts/Gameplay/World/BeatingGlareSystem.cs) at `DayBand.Height` with and without head cover. An interior or `ShadePart.Covers` interrupts exposure. A cast shadow alone offers no protection. Contrast a surviving vault with a roofless wall. Separately check Look and [cover from sky-sari dives](Assets/Scripts/Gameplay/Items/ShadePart.cs) via `CoversFromAbove`. Broken standing cloth can still give shade. An intact ridge awning protects nine upper cells and leaves the lower lane exposed. Check damage, removal and the shared Waystation and Skycup art. Keep brine distinct from drinking water and camp remnants distinct from hospitality.

- Let a gust travel across the scene. Stagger loose grains, brush tips, cloth edges and brine ripples with one wind direction, varied phase and local shelter. Pin roots and fastenings. Ease into weather changes without resetting the loop. Animate while waiting between turns. Game time still owns weather, growth, print age, damage and depletion.
- Begin a small, low puff at the pushing foot on the **first moving frame**, including desert sand. Test the player and another creature from the side. Keep dust away from the hips and suppress it on wet ground. Vegetation parts at contact, water ripples from entry and both settle. Watch two cycles, interruption, pause, sight loss, reentry and cleanup.
- Block three genuinely different performances for substantial new motion. Change weight, trajectory or rhythm. Verify anticipation, contact, consequence and recovery at real speed, then frame by frame. Use body landmarks and visible bounds so replacement sprites work. Check diagonals, attacks and reactions against the brightest floor. Keep approved combat timing intact. Preserve hazards and remains while their world owners persist.

### Integrate without changing the rules

- For fresh wilderness use [BeatingCompositionPlan.IsWildernessZone](Assets/Scripts/Gameplay/World/Generation/BeatingCompositionPlan.cs), `BeatingCompositionBuilder`, `BeatingRuinFragmentsBuilder` and `BeatingPassageBuilder`. Check final placement after population and upper layouts. Keep named places, lairs, sinkhole mouths, the Tenth Fire and abandoned counters on their own pipelines. Review special sites individually for shared rendering regressions.
- **Vary the drawing of wear while preserving the surface.** [BeatingPassageBuilder](Assets/Scripts/Gameplay/World/Generation/Builders/BeatingPassageBuilder.cs) marks approaches as `BeatingSurface.Track`. That flag affects placement, Look and [seasonal eligibility](Assets/Scripts/Gameplay/World/BeatingWildGround.cs). Only eligible loose sand takes [scorpion prints](Assets/Scripts/Gameplay/World/SandPrintPart.cs). For a fading trail, vary the width, continuity and contrast of the worn line in [BeatingRelief](Assets/Scripts/Presentation/Rendering/BeatingRelief.Crossings.cs). Keep packed sand distinguishable underfoot. Preserve the approach mask, material flags, saved terrain, saltbriar roots and buried camp finds. Compare those values and actions on the same cells before and after.
- Seed cosmetic decisions by stable world coordinates and owner identity, independently of gameplay randomness, visit order, display resolution and current visibility. Generate once. Persist meaningful selections on their real owners. Respect old unmarked saves, harvested or broken objects and player edits. Never rebuild a visited floor to install the art. Preserve collision, resources, encounters, turn costs and sight.
- Trace [the renderer](Assets/Scripts/Presentation/Rendering/) through `EnvironmentSpriteRenderer`, `FlatPixelBeatingMaterialsCatalog`, `BeatingRelief`, `ArchwayArt` and `PeatWorksFog`. Check `RegionalAtmosphere.Sky`, `.Air`, `.FootDust` and [RegionalSky.shader](Assets/Resources/RegionalSky.shader) before adding a layer. Dry sand, heat and footsteps already have live effects.
- Reuse atlas pages, shared materials and bounded masks. Cache stable surfaces. Update only dirty regions and affected joins when ownership, light or visibility changes. Keep wind and lighting off the full redraw path. Avoid per-cell objects, per-frame allocations and new texture uploads on every step. Compare incremental output to a forced repaint, then inspect the actual shader pixels in play.

### Run and resume a regional overhaul

At the start of a desert campaign, create or resume `Docs/ArtReviews/Beating/README.md`. Track each formation, boundary and shared system there. Record the branch, baseline, candidate revision, seed, camera marks, evidence, corrections, test results, unresolved issues and next action. Update it after each pass and before pausing. On resume, check the actual worktree against that record. Give each formation a first pass before returning to unfinished refinements. Keep verified candidates distinct from user approvals.

1. **Baseline and plan.** Record the revision and protect unrelated work and personal saves. Survey all six formations at normal zoom. Rank observed problems by gameplay impact. Review the plan for repeated shapes, false cues, lore, feasibility and frame cost until another review stops changing the decisions. Use an isolated save and [verification clone](Tools/CloneVerification/README.md).
2. **Prove the direction.** Start with a Dune Belt crossing, a quiet Salt Pan and a Brine Lens with a live state change. Compare the existing and revised walks. Iterate on arrangement first, native shapes second, lighting and motion third. At each pass fix the worst misread and replay the failed shot. Get an independent unlabeled first read where possible. Record blind, informed and self-review separately. Then carry the successful choices through the remaining formations and their boundaries.
3. **Test play separately.** Cross both levels, fight, inspect, harvest, destroy, leave, return and reload. Verify a fresh seed, an older save, a busy site and a quiet control. Include the saltbriar cycle, washed prints, a [buried flask](Docs/Verification/SeasonalWorld/ScouredCamp/README.md), a depleted deposit and a changed wall. Run relevant Unity EditMode suites and confirm actual matched tests, failures and skips.
   - For generation and drawing, check `BeatingComposition*`, `FlatPixelBeating*`, `BeatingPolishTests` and the affected upper layouts, including `SaltShelfTests` and `StrandlineTests` for raised mining.
   - For trail changes, include [passages and crossings](Assets/Tests/EditMode/Presentation/Rendering/FlatPixelSoddenTravelTests.Crossings.cs) and [ground memory and rim states](Assets/Tests/EditMode/Presentation/Rendering/FlatPixelSoddenTravelTests.OuterFlats.cs) under `FlatPixelSoddenTravelTests`. Exercise loose and packed sand, seasonal finds and spent crust with `SandPrintTests`, `DesertBloomTests`, `ScouredCampTests` and `BrineRimStockTests`. Verify prints on naturally generated ground too. The print fixture replaces its test patch with clean sand.
4. **Show the work.** Share matched in-game before and after screenshots at milestones, in daylight and at night, plus downloadable real-time gameplay of walking, fighting and using the changed feature. Match seed, zone, position, elevation, facing, equipment, camera, weather, tick and inputs. Use normal fog and HUD first. Label any unobstructed whole-chunk survey separately and keep reveal overrides out of play. Record source art, prompts, tests, corrections, unresolved cases and the next action with the evidence.
5. **Measure 60 FPS honestly.** Use [FrameStudy](Tools/FrameStudy/README.md) on matched standalone builds and hardware, typically 1920×1080. It archives committed files. Adapt the forest probe to verified Beating routes, check its zoom overrides against the default camera and use the same probe on both revisions. Measure cold entry before warmup. Separate timing from recording. Repeat runs and reject mismatched tick or position traces. Split idle, whole walks and actual movement frames. Report counts, median, p95, p99, worst frame and misses over 16.67 and 33.33 ms. The forest landmark run averaged 114 FPS yet missed 16.67 ms on 156 of 224 steps. Investigate spikes without reducing visual quality.

## Floodland visual overhaul · The Sodden

**I want to see the sky under my boots before I can see how to cross.** A pale apricot evening hangs upside down in tea-black water. A few drowned trunks cut the reflection. Round a screen of reeds and a sliver of dry board catches the light. For the first time in a long while you can imagine getting your feet dry. The flood still feeds people. Show where they work, what they mend and where they refuse to go.

At normal zoom the player must find the gold hood, a nearby threat, the next dry step, the costlier wet shortcut and both ends of a climb. Let the player discover the history on a second look.

- **Regional overhaul.** Work autonomously through the six formations, their boundaries and the places affected by shared changes. Implement the art and composition in Unity. Continue through critique, corrections, tests, footage and benchmarks.
- **Focused correction.** Reproduce the misread, fix it locally and replay that shot and adjacent states. Check other users of shared assets and benchmark affected routes when rendering cost changes.
- **Review or mockup.** Keep the scope to the requested study. Use a disposable game build for in-game mockups. Label concepts and preserve production assets.

### Start or resume a Sodden branch

Check `git worktree list`, `git branch --all`, `df -h .` and any existing `Docs/ArtReviews/Sodden/README.md`. Resume an existing worktree only when assigned to continue that campaign and the previous worker has handed it off. Check its status, commits and evidence before resuming. Preserve the original baseline. A clean worktree may still be in use.

For a new campaign, create a dedicated worktree **from freshly fetched `origin/main`**. Keep local `main`, `feature/sodden-lighting`, other agents' work and personal saves untouched. Use this example from the repository root, substituting an unused branch name and directory if either is occupied.

```sh
git fetch --no-tags origin &&
  git worktree add --quiet --no-track --no-checkout -b feature/sodden-visual-overhaul ../caves-of-ooo-sodden origin/main &&
  cd ../caves-of-ooo-sodden &&
  git sparse-checkout set --cone Assets Packages ProjectSettings Tools Lore Docs/ArtReviews \
    Docs/Verification/FrameStudy/Sodden Docs/Verification/WorldVisualPass/Wayside \
    Docs/Verification/WorldVisualPass/ReedMaze Docs/Verification/WorldVisualPass/PeatCuts \
    Docs/Verification/WorldVisualPass/Trestle Docs/Verification/WorldVisualPass/OpenMire &&
  git checkout &&
  test "$(git rev-parse HEAD)" = "$(git rev-parse origin/main)" &&
  git rev-parse HEAD origin/main
```

Verify the two IDs match on a new start and record the baseline. Expand with `git sparse-checkout add` as needed. Create or resume `Docs/ArtReviews/Sodden/README.md`. Track the branch, revisions, seed, camera marks, formation and boundary coverage, decisions, evidence, corrections, remaining risks and next action. Update it after each pass and before pausing. Commit verified milestones on the feature branch. Push or merge only as explicitly requested.

### Find the living floodplain

- Read the [canon guide](Lore/10_Bible.md), [second spine](Lore/11_SecondSpine.md), [geography](Lore/History/02_Geography.md), [history](Lore/History/03_History.md), [material culture](Lore/History/08_MaterialCulture.md) and [mystery ledger](Lore/MYSTERY-LEDGER.md). Check the [floodland plan](Docs/SODDEN-COMPOSITION.md) and [excavation](Docs/DROWNED-LEDGER-COMPOSITION.md) against current gameplay. Older voxel studies may describe different presentation.
- Study the [Grovelands](Docs/GROVELANDS-COMPOSITION.md), [Salt and shade](Docs/ArtReviews/Beating/Five/README.md), [second Beating pass](Docs/ArtReviews/Beating/Read/README.md) and [previous Sodden walks](Docs/Verification/FrameStudy/Sodden/Walking.md). Bring forward their lessons about quiet stretches, rare landmarks, believable wear and the timing of a reveal. Let water set the rhythm here.
- Follow `BiomeType.Sodden` through [OverworldZoneManager.CreateSoddenPipeline](Assets/Scripts/Gameplay/World/Map/OverworldZoneManager.cs). Fresh wilderness uses [SoddenCompositionPlan.IsWildernessZone](Assets/Scripts/Gameplay/World/Generation/SoddenCompositionPlan.cs) and [SoddenCompositionBuilder](Assets/Scripts/Gameplay/World/Generation/Builders/SoddenCompositionBuilder.cs). The fallback uses `JungleBuilder` and `SoddenFormationBuilder`. Inspect the final population, waysites and conditional upper layouts. Keep named places, sinkholes, district overrides and runtime points of interest on their own pipelines.

**Let one mystery survive.** Try at most one rare trace of older cultivated technology where a present-day use already makes sense. At a real [DuckboardLanding](Assets/Scripts/Gameplay/World/Generation/Waysites.cs), a worn patch on the hook post might line up with a hollow root and one dead leaf on the opposite bank. Or a fresh peat cut might expose a single copper repair among torn strands of bog timber. Show a response across the water only when both banks are already visible and a real action caused it. Preserve the uncertainty of the vanished ferry. The study of wooden teeth belongs at examination scale only. Leave the Ledger's three witnesses and their clues intact. Add no new lore claims, interactions, rewards or misleading signals.

### Walk the six formations

Use a [verification clone](Tools/CloneVerification/README.md), isolated save, normal player, equipment, HUD, controls and default zoom. **Turn fog of war off for Sodden development and testing in the disposable recorder only.** Adapt [BeatingRun](Tools/FrameStudy/Beating/BeatingRun.cs) with an active route table and `COO_DESIGN=1`. Verify the design marker, all 2,000 ground cells and the upper sheet on both revisions. Label revealed footage. Keep production visibility intact and run separate regression checks for ordinary fog, memory and hidden actors.

The [seed 65 inventory](Docs/Verification/WorldVisualPass/Wayside/AddressReview.md#sodden) sampled addresses independently. Verify the following walk in one save, east from `Overworld.14.2.0` to `Overworld.19.2.0` and back. Log actual departure and arrival cells, elevation and return. Try off-center transfers so fallback landings cannot conceal a bad seam.

| Expected formation | Compose the approach | Protect the decision |
| --- | --- | --- |
| 14,2 · [Reed Maze](Docs/Verification/WorldVisualPass/ReedMaze/README.md) | Follow a diagonal opening between staggered screens. Compare the four inlets at 13,1. | Distinguish passable rushes from solid woven walls. Keep the breaks through the channels legible. |
| 15,2 · Drowned Copse | A few pale forks cut into reflected sky. Leave one long gap between trunks. | Keep the maw-toad visible through mist and a moving actor distinct from its wake. |
| 16,2 · [Peat Cuts](Docs/Verification/WorldVisualPass/PeatCuts/README.md) | Stagger short banks around a dry return. Contrast the broad work face at 19,1. | Show why a short board crosses here. Keep the basket, cut face and exit accessible after damage. |
| 17,2 · Bog Face | Catch the light on a high lip above a dark wet face. Reveal a bypass as the bank turns. | Preserve the stair foot, working top and lower route as three readable spaces. |
| 18,2 · [Causeway](Docs/Verification/WorldVisualPass/Trestle/README.md) | Two short trestles turn across an island. Compare the single reach at 17,1. | Keep dry deck, passing bay, wade beneath and dry detour distinct. |
| 19,2 · [Open Mire](Docs/Verification/WorldVisualPass/OpenMire/README.md) | Hold a long, almost empty reflection. Compare the island chain at 14,3 with the outer bypass at 17,3. | Keep the shore traceable in rain and at night. Preserve space to stop and turn. |

Survey neighboring views across the region and another seed. Compare two structurally distinct approaches per formation. Vary sightline length, the side carrying the visual weight and the timing of a reveal. Preserve formation weights, reciprocal three-cell dry approaches and quiet stretches with no visible trail. Keep continuous board routes special to the Causeway in ordinary wilderness. Test a bearing from several entrances on intended and shortest reversible routes. If both walks genuinely lose direction, try promoting one existing silhouette. Compare against leaving it alone. Preserve intentional solitude.

### Build for the player in motion

Review the plan for repetition, false cues, lore, feasibility and cost until further critique stops changing priorities. Begin with Drowned Copse, Causeway and Open Mire. Try an original moment of wonder on a real walk. Revise the large shapes first, then the native sprites, then the light and motion. Give all six a first pass before repeatedly polishing favorites.

Use the [live 16×24 pipeline](Docs/LIVE-16X24-ART-DIRECTION.md#required-production-pipeline-and-agent-handoff). Ground ImageGen studies in gameplay captures. Extract footprints, pivots, parts and states, then build editable native sprites or deterministic painters. Retain Flat16x24, square pixels, Point sampling, current actor scale and approved motion. Keep the low mint outline at the visible adjacent object's base, including diagonals. Leave open ground quiet. Check unlabeled at 1×, in silhouette, grayscale and beside the traveler. Preserve [one block of elevation](Docs/WALKABLE-UPPER-LEVELS.md). Design wet faces and walkable tops together. Let a short cut, seep or repair begin at a real edge. Test irregular runs with the sides hidden. Sort trunks by their feet, reserve their backdrop and cut back only what obstructs the moving player.

| Light | Try | Revise if |
| --- | --- | --- |
| Dawn | A silver opening in low mist, interrupted by a snag. | The glint joins two banks into a false crossing. |
| High sun | Bottle-green shade, straw tips and dry timber against black water. | The hood vanishes or reeds read as a wall. |
| Dusk | Apricot sky below the feet and copper along the newest peat cut. | A highlight implies harvestable stock. |
| Night and rain | A few warm working lights, wet board edges and broken rings on open water. | A real threat, stair or change of depth disappears. |

Inspect the existing fen pass in [RegionalAtmosphere.Sky](Assets/Scripts/Presentation/Rendering/RegionalAtmosphere.Sky.cs) and [RegionalSky.shader](Assets/Resources/RegionalSky.shader), [wind masks](Assets/Scripts/Presentation/Rendering/EnvironmentSpriteRenderer.Wind.cs), `PeatWorksFog`, `PeatWorksRelief` and `FlatPixelSoddenTravelCatalog` before adding layers. Anchor reflections to disclosed water. Interrupt them at trunks, shorelines and decks. Let one gust travel across ripples, pinned reeds and low mist with varied delays and shelter. Keep ambient motion alive between turns. Start wakes and part vegetation at foot contact for player and creatures. Test two cycles, pause, interruption, weather change, sight loss, reentry and cleanup.

### Prove the water and routes still work

- **Check real owners.** [Floodwater](Assets/Scripts/Presentation/Rendering/FlatPixelFloodWaterCatalog.cs) over grass is a permanent, ownerless coating shared with the Spread. Compare the Sodden pilot at 16,5 with 18,10 and Spread controls at 6,8 and 8,6. Distinguish passing rain, live or empty `MirePool`, `PeatBog`, `FirmMirePart` states and dry boards. Recheck after depletion, removal and reload. Keep Look, damage, movement and visual cues consistent. Respect saved edits and old flat layouts. Never regenerate a visited floor to install art.
- **Test the two levels.** With climbing disabled, reach the exits, focal point, cave approaches, work sites and stair feet on the ground. Restore climbing and test reversible routes on both levels. At 18,2 verify the earlier ascent near (47,8), fight on deck, save on top, break a loose approach board, return and wade beneath near (50,8). Check coating damage on exit and reload under the span. Keep steps and structural supports protected.
- **Visit exceptions.** Check the Quiet's Door at 16,1, Spivenor at 16,4 and Drowned Ledger at 17,5. Sumphold at 15,6 belongs to the Spread. On eligible fresh saves follow the [district](Assets/Scripts/Gameplay/World/Generation/SoddenDistrictPlan.cs) from dressing shelter at 15,7 through cutbank crossing at 16,7 to the abandoned peat works at 17,7. Check the toll, southern dry bypass, direct wade, repairs and stock. At 17,9 distinguish the surface vent from the passive mineral trace below.
- **Run Unity EditMode.** Cover affected `SoddenComposition`, `SoddenDistrict` and `FlatPixelSodden` suites, the six formations, `SoddenTrestleMovementTests`, `CausewaySteamSeamTests`, `PeatShelfTests`, `FlatPixelFloodWaterTests`, `FlatPixelCausewayUpperTests`, `FlatPixelDrownedLedgerWaterTests`, fog and shared neighbors. Confirm actual matched cases and compare passes, failures, skips and inconclusives against baseline.

### Review and deliver the Sodden

1. **Review recognition and play separately.** Watch unlabeled walks at normal speed. Ask where a newcomer would step, where a returning player would fight and which shape a pixel artist would simplify. Seek independent critique. Distinguish fresh human feedback, informed AI critique and self-review. Fix the worst misread and replay the same shot. Only the user approves a candidate.
2. **Measure consistent 60 FPS.** Seed cosmetic choices independently of gameplay randomness. Cache stable surfaces, update changed joins and compare incremental frames with forced redraws. Avoid per-frame allocations, cell objects and full uploads on every step. Use [FrameStudy](Tools/FrameStudy/README.md) on matched committed standalone builds and hardware at 1920×1080, default zoom. Separate recording from timing. Repeat identical input traces three times and reject position or tick mismatches. Measure cold entry before warmup. Separate idle, whole walks and movement frames. Report counts, median, p95, p99, worst frame and misses over 16.67 and 33.33 ms. Investigate spikes without sacrificing visual quality.
3. **Show the result.** Share matched before and after in-game screenshots by day and night, a phone-friendly comparison and downloadable real-time gameplay of travel, rain, combat, wading and using the changed sites. Match seed, zone, position, elevation, facing, equipment, camera, weather, tick and inputs. Label whole-chunk surveys separately. Include prompts, source art, corrections, tests, unresolved cases, branch and commits.
