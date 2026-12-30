# Grovelands composition system

## Regional composition candidate, December 2026

At play size, find the traveler, the next stretch of safe ground and a way
onto the bank. Then look for the clearing's main shape. The smaller find
should reward a second look. Judge all three at normal zoom with fog on.
Use an unobstructed view of the 80 × 25 floor to check spacing and seams.

The Grovelands lie around the Stump. Water seeps through the northern arm,
roots cross the western slope, the Choir gathers near the Cathedral, shelves
spread along the return and soil reclaims the southern plots. The floor
borrows a little of the next region's character at an entrance. The old
material shows through where a footpath wears it away. Loose chitin, a
boot and pale threads belong to the compost beds. A violet fan marks a
turn in a real wall of fungus. Each detail draws from the in-game descriptions
of the columns, shelves, sign and rows.

| At this scale | Design choice | Where to change it |
|---|---|---|
| The whole wood | Count available wilderness only. Aim for 35% quiet, 30% natural, 20% minor, 10% major and 5% exceptional. Separate the largest landmarks and avoid repeating a silhouette next door. | `GrovelandsAtlas` |
| The journey | Keep a shared three-cell entrance and a straight landing. Let each branch meet a different part of the trail. Use the longer shoulder for a return, a narrow passage or a clearing. | `GrovelandsCompositionPlan.Routes` |
| The frame | Place related stands together. Leave gaps between short vine walls. Reserve the ground behind a rare elder so younger trees cannot grow through its trunk. | `GrovelandsCompositionPlan.Canopy` |
| The floor | Show a little high water, buried root, old furrow or fallen spore close to the growth that produced it. Filter light through the local canopy. | `GroveImprint.Reaches`, `GroveImprint.Subsoil` |
| A step | The player stays visible behind the turf. Real fruit and rows stay under passing feet. Keep the stair tread distinct from the landing and keep the top quiet. | `EnvironmentSpriteRenderer.UpperLevel`, `GroveBank.shader` |

The twelve layouts describe the space a player moves through. Cathedral
and Procession use repeated forms to guide the eye. Corridor, Divide and
Threshold put the emphasis on a passage. Basin, Crescent and Archipelago
open around a pocket or a fork. Overgrowth, Rupture and Wilderness break
up the sides in different rhythms. Monument reserves a single elder.
Each can occur in all four formations. A field still needs a barrow aisle.
A fen needs dry land between its basins. A grove needs access to its seep
and grown sign. A fruiting wall keeps room to walk around its tips.

### Where the ground wears away

Leave a three-cell landing on all four sides for travel. Only some of those
openings have worn down to soil. A narrow trace may fade halfway to the
spring. A pair of entrances can share a corner of the wood and leave the
middle quiet. If all four landings show wear, give them two separate bends.
Look for a return around the outer shelves or a short cart lane between
working beds. Keep stretches of moss where light, columns and open space
do the work of a trail.

The plan records the bends as it lays out dry ground. Two sides of a
boundary sample the same world coordinate for traffic. The result is
stable across visits and independent of the order in which zones load.
The ground keeps its normal movement rules. Wear cannot guarantee safety
or reveal what occupies a cell.

`GroveImprint.Trails` rounds the bends at native resolution. Blend the
wear into the existing soil plate before adding roots and the marks of
the local formation. Keep the brightest chips dimmer than fruit or gear.
The plate is built on entry. Walking, wind and changes in lighting reuse
it. The material only shows this layer on visible, uncovered moss.

See the [regional field study](Verification/FrameStudy/Forest/Region/README.md)
for matched daylight, night, normal sight and survey captures.

### One more landmark, if the approach needs it

After the last bank, reward and stair are in place, `GrovelandsLandmarks`
walks from the entrances to the nearest dry point at the heart. It checks
the forward view on a route favoring the trail and again on a shortest
dry route. A clearing with a strong bank, wall of fungus or body of
water already in view can keep its open floor. Quiet sites always do.

Five combinations of formation and layout can lend a different silhouette
to **one existing timber tree**. The tree must substantially shorten a
long stretch without a visible landmark on both walks. A wider view must
agree. The tree gets no extra footprint. Stairs, food, small finds, elder
trees and the trail all have priority. The mark stays with the tree on
save and disappears when it is cut down. Older floors keep their trees.

The Bell Tree raises its flowers for a live, hostile mosshulk near its
roots. Look and Examine explain it from the visible trunk. Neither needs
to disclose the beast's cell. See [the five stories and proposed uses](GROVELANDS-LANDMARKS.md)
and [the matched field study](Verification/FrameStudy/Forest/Region/Anchors/README.md)
for examples, the selection rules and their limits.

### Gameplay and saves

- The manager builds the atlas once for its current map. The atlas uses
  its own seed. It reads neither neighboring chunks nor the encounter RNG.
  POIs, lair entrances, settlements and dedicated story maps keep their own plans.
- Fresh wilderness records its layout and prominence on the grass at two
  opposite corners with `GrovelandsSite1`. A single surviving corner suffices.
  A floor without the mark uses the earlier plan. Existing supports,
  harvested plants and removed trees always come from the saved zone.
- Every bank is one block high. Test the dry ground route independently of
  the upper route. Keep working stair pairs, a useful target, room to speak
  and a way to the cave. The crowded-site fallback searches along dry steps
  before placing a shelf. It leaves the first sheltered log behind the fungi.
- Keep the standard player and the platform art selector. The traveler
  cutaway uses the on-screen feet during a step in Original mode. The other
  platform styles keep their own art. A felled elder has no successor.

### Earlier design record

The remaining sections document the original September 2026 implementation
and its verification. The regional pass above changes the arrangement and
the Flat16x24 rendering of new wilderness.

## Intent and art direction

Grow places, not uniform scatter. Preserve the four shipped formations and the
Choir's grown material culture: open cathedral floors, water-veins, concentrated
fruiting shelves, and ordered beds of the half-reclaimed. Preserve two-color
voxel objects. Reuse actual modeled native blueprints so harvesting, damage,
occupancy and interaction remain authoritative. No new decorative-only objects.

## Verified architecture and corrections

| Existing behavior | Design consequence |
|---|---|
| JungleBuilder scatters trees before formation placement | Replace only wilderness Grovelands terrain with composition-aware growth. |
| Formation selection is stable by zone identity | Preserve selection; world seed varies layout and local character. |
| Formation runs at 2500, connectivity at 3000 | Reserve spaces before growth; retain existing reachability repair and final connectivity. |
| Grove has guaranteed seep/sign; field has 2–4 caches | Preserve signatures and loot budget, vary their arrangement. |
| Voxel renderer supports four chunks; ring supports eight | Extend supported wilderness Grovelands through a shared predicate, retaining native fallback for unmodeled entities. |
| A biome can contain authored POIs and mountain summit groves | Exclude authored sites and retain the existing summit builder. |

## Implementation sequence

1. Pure deterministic plan: focal clearing, secondary openings, shared dry edge
   approaches, regional moisture/growth fields, bounded beds and shelf spaces.
2. Native terrain realization: clustered canopy and understory, quiet floors,
   then existing formation mechanics consume the planned focal spaces.
3. Wider voxel presentation for wilderness Grovelands, no generated-world replay
   in rendering. Four formation seed sheets and live spawn inspection.
4. Seed, boundary, signature, reachability, native-ownership and regeneration
   tests; review, fix, regression sweep and living evidence.

## Verification and performance

Run meaningful RED tests before implementation. Check same-seed repeatability,
different-seed variation, shared neighbor portals, open reserved approaches,
signature exclusivity and unchanged loot ceiling. Exercise actual native
generation, not just plan masks. Inspect multiple layouts rather than manually
editing a showcase. Keep generation bounded to chunk-sized arrays; no new
Update loop, new renderer cache, or per-frame regeneration. Emit a composition
diagnostic with formation, seed, focal point and growth counts. No performance
or balance claims from static screenshots. This is CoO-original design, not a
Qud parity port. Deferred: new bespoke model families and new ambient audio;
this phase uses the already shipped voxel kit and native gameplay affordances.

## Review and iteration log

- G01: RED at compile time because the composition types and formation seam did
  not exist. G02: 38 targeted checks passed after implementation.
- G03: two expected renderer-boundary failures identified the remaining four-chunk
  restriction. G04: 110/113; prior renderer scope pins exposed that sinkhole mouths
  were not in WorldMapAuthoring.Places. Added SinkholeSites exclusion instead of
  weakening those existing pins.
- G05: rendered all four formations at three seeds. Visual finding: reserved
  openings swallowed too much canopy. Added explicit complementary copse masses,
  mirrored with the bed arrangement; kept regional field sampling independent.
- Independent source review found three material issues: fen realization still
  used legacy waterways, late solids intruded on reserved approaches, and the
  shared pipeline reached POIs. G06 reproduced six failures. Fixed water/placement
  guards and made composition an explicit wilderness-only pipeline choice.
- G07: 118/119. The remaining assertion found the intentional GroveSeep destination
  at the center of the dry approach mask. Excluded its single terminal cell and
  explicitly asserted that the seep remains real water. Surrounding approach cells
  still must remain dry and open; no blanket water exemption.
- G08: twelve actual voxel renders show stronger vegetation masses and distinct
  formation spaces. All twelve report zero missing voxel mesh mappings. Field
  examples carry 55–67 row entities and 2–3 caches, within the original 2–4 budget.
  These are terrain/formation previews, not full population or gameplay captures.
- Added native snapshot tests comparing real blueprint/position and water state
  despite different caller RNG histories. This bounds determinism to the composed
  terrain and formation; other legacy pipeline stages retain their existing RNG.

## Authoring controls and boundaries

`GrovelandsCompositionPlan` owns the biome rules: clearings, bed extents/stages,
mirrored group placement, dry approaches, local canopy groups, and regional
moisture/growth. `GrovelandsCompositionBuilder` translates those masks into the
existing Grass, Tree, Bush and VineWall native entities. The formation builder
uses planned spaces while retaining its signature mechanics and reachability
repair. The plan is generation-only; renderers never reconstruct destroyed growth.

World seed controls local composition and character; zone identity retains the
shipped 3:2:2:1 formation weighting. Character changes canopy intensity; moisture
changes understory density. Neighbor dry portal positions agree by hashing the
shared boundary. Regional influences sample adjacent world coordinates. Local
fen channels intentionally terminate inside the chunk; this does not claim a
world-spanning hydrology simulation. Existing final connectivity may open further
routes. No new creature AI or ambient sound was introduced.

Voxel rendering extends to authored wilderness Grovelands; town, sinkhole and
special doll-site identities retain their previous art routing. A finite static
zone-address set avoids parsing/allocation during entity recipe resolution.
Source art, palette, camera and full-reveal configuration are untouched. Existing
unsupported native entities keep the presenter's fallback instead of disappearing.

- G09 full suite: 11,863 tests, 11,829 passed, 34 failed. Exact-name comparison
  with P16 shows the same 32 baseline failures plus two new regressions: exposed
  MendleafPlant missing its voxel mapping, and a projected raised-body pick just
  outside the zone. Added a narrow MendleafPlant→green Bush art-family fallback
  (original entity/Harvestable unchanged), and reject out-of-bounds ground picks
  before raycasting. This preserves the existing invalid-pick contract; raised
  hits inside the zone still use their real geometry. Both failures were existing
  regression tests, not newly weakened assertions.
- The independent re-review cleared the three composition issues. Strengthened
  native repeatability preconditions to require both builder calls to succeed.

- G11 final targeted gate: 357/357 passed, zero compiler errors, including the
  newly exposed mapping/picking regressions and all composition adversarial cases.

## Reproducing the visual review

With the editor closed and the MCP server running, invoke the installed Unity
binary with `-batchmode -projectPath <repo> -executeMethod
CavesOfOoo.Editor.GrovelandsCompositionPreviewBatch.Run -quit -logFile <log>` and
set `GROVELANDS_PREVIEW_OUT` to a new output directory. The batch creates twelve
actual voxel renders (four formations, three seeds), logical plan signatures and
an object-count receipt. It does not save scenes/assets or persist preferences.
Camera pitch is the existing gameplay surface; these previews omit the HUD,
native population and live lightmap. Inspect the ordinary game separately.

Visual artifact: `Verification/VoxelWorld/G08-composition-preview/contact-sheet.png`.
The final terminal-seep and picking/mendleaf fixes do not change these selected
preview geometries; native gameplay verification is recorded separately.

## Final verification and handoff

G12: 11,863 total / 11,831 passed / 32 failed, zero compiler errors. Exact failure
names match the recorded P16 baseline; zero new failures. G11 targeted: 357/357.
New composition fixtures contain 36 cases, including seeded loops, reproduced
review failures, full-mask approach checks, POI exclusions and native repeatability.

Normal Unity bootstrap + N verified Overworld.2.6.0 at (40,12), walkable, world seed
966875690. The native chunk contains 68 Tree entities, 83 CompostRows and 2 caches;
voxel presentation reports 31 mesh replacements, zero missing, no failure. Full
reveal and 3D mode are true. Captured and visually inspected the real gameplay
camera: clearings separate the growth masses and the player reads against open
floor. Left Unity playing the fresh game. Live evidence and image:
`Verification/VoxelWorld/G10-composition-final/live-verification.json` and
`live-spawn.png`.

Can verify: native layout/ownership, seed determinism within the composition
stages, tested reachability and approach reservations, rendering state, twelve
preview images and actual fresh-game startup. Cannot infer: extended play balance,
player preference, or hitch-free runtime from these checks. Later gameplay effects
and legacy landmark/population stages can change the generated ground; this is
not a permanent ban on blocking or wetting paths. Existing saved/generated chunks
are not rebuilt or migrated.

Preservation boundary: new planner, terrain builder, tests and preview tool are
included directly. Six modified existing native files remain installed in the
mixed working tree; the exact delta, source hashes and reverse-apply verification
are recorded under G10 rather than absorbing unrelated foundation changes.
No palette, model assets, camera, spawn address or visibility options changed.
