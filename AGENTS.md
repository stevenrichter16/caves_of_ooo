# Caves of Ooo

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
