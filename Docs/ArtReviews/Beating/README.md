# The Beating · art review

Started 2026-12-30 14:15 UTC on `feature/beating-visual-overhaul`. Fresh `origin/main` and worktree HEAD both resolved to `18d3de5428c3b2b78ee8ede46b863b4025aad5f4`. A sparse checkout and disposable clone keep the live project, wildlife work and personal saves separate. All changes are candidates for the player's review.

At the ordinary Flat16×24 camera in hard light and at night, read the gold hood, approaching danger, next dry step and real cut through the rise first. Distinguish actual shelter from a cast shadow. Keep equipment, combat, material flags, sight and elevation intact.

| Seed 65 · main walk | Intent | Control | State |
| --- | --- | --- | --- |
| 19,12 Ruin Field | Find a street through broken rooms | Roofless wall and vault | Surveyed · drawing open |
| 19,13 Caravan Road | Follow freight wear to a busy well | 14,14 and dry court | Surveyed · drawing open |
| 19,14 Dune Belt | Feel exposed before the cloth appears | 0,14 and broken shade | Surveyed · drawing open |
| 18,14 Salt Pan | Let distance and silence carry the view | 1,14 and spent sockets | Surveyed · drawing open |
| 17,14 Wind Barrens | Read the wind and find a lee | Burning stand and clear lane | Surveyed · drawing open |
| 16,14 Brine Lens | Pick a way through moving water | 17,13 plate at 40,14 | Surveyed · drawing open |

The five seams in walk order, off-center return landings, a second seed, named sites, visibility memory, upper and lower travel, variable wear, cloth, foot contact, rain and low light remain open. Record captures, tests, critique and timing with each pass. Next action is a normal-camera survey before committing to an arrangement.

## 14:15–14:30 UTC · B0

The unmodified data and renderer from `18d3de542` ran in the Unity 6000.3.4f1 Mac standalone. The first survey covered 23 addresses at 1920 × 1080, day 3010 and night 9010 on seeds 65 and 777. A second look at seed 65 used 1280 × 800. The initial sighted read was by the author. The [playable block-in](Study/camera.tsv) kept the hood, HUD, actors, edges, raised routes, weather and fog. [Exposure study](Study/Exposure.md) and [work study](Study/Work.md) record the exact prompts and reference order. These images are concepts only.

1. The bright square under the awning competes with the actual shelter. On the reversible west climb from (46,21) in 19,14, tick 3010, the trace enters the deck at 3060 and real shade at 3130. The hood and cloth merge where the traveler stops. A knee-high warm gust also runs across pools. Prioritize the two-level read, body separation and wet/dry boundary.
2. Independent of texture, the through routes make similar crosses. The stone courts and packed lanes have near-identical value. The repeating salt bars are particularly misleading beside actual seams. The west pan control at (35,12) is close to a sight blocker. Keep it as a fog check and look from another bank.
3. The independent views have open space but very little sense of scale. Regular stipple on the raised decks, looping waves, the small grass triangles and uniformly round stones break up the visual rhythm at tile intervals. Night leaves a brown veil over almost every subject.

**Plan review 1.** Rejected changing layout generation or adding a large static prop. Physical approaches, active perches, old floors and rewards already have owners. The comparisons can use the long and bent dune approaches, flat and terraced shore, road in either axis, and courts viewed axially and across the street. Use the existing clearings. Look for a bearing from both approaches before considering promotion.

**Plan review 2.** Avoid the same heroic shape in each view. Cross wind over the road. Let it swallow the end of a stone grid, then straighten into bare bands of unimpeded travel in the barrens. Keep the indigo silhouette exclusive to real shade. Salt can remember the shape of lost leaf-light as a single eroded impression with woven edges. It grants nothing. Separate the scrape cue at a living rim, the cold facets of a real deposit and the glancing silver on water. Keep the dry foot of each cut still.

**Plan review 3.** Use one stable point-sampled ground image under the existing wind mask. Clip specialty marks to disclosed native material. Weather and contact must use the moving clock and existing masks. No live queries during fog drawing or new mesh per cell. Replay all six after the first composition change, then focus on readable shapes, light and timing. Further review produced the same order. The next decision needs actual pixels.

**Baseline checks.** [Suite filter](../../../Tools/FrameStudy/Beating/tests.txt) matched 1,752 tests, 1,743 passed, 6 failed, 3 inconclusive and none skipped. All six failures were the Stump brine texture assertion in `StumpBrineSubmittedMarksRemainAuthoritative` (Peat Works relief submitted in place of beating-materials). Three `WarmRegionalAuthorityLookupDoesNotAllocateAndStillReadsCurrentMap` positive controls could not detect an allocation. Both BeatingPolishTests.cs and FlatPixelDuneReliefTests.cs contribute to the 228 FlatPixelBeatingMaterialsTests. No tests changed. At 17,13 the wet mark at tick 2010 and dry High Sun at 16330 gave a peel then scrape via the actual inventory command with a staged scraper. The brine remained 90. The cloth and wall damage controls in the [state takes](../../../Tools/FrameStudy/Beating/states.tsv) are explicit fixtures, distinct from live fighting.

## 14:31–14:38 UTC · B1, mass and registration

Probe revision `24d1e69cb` on baseline and the first in-progress imprint. Thirteen 1920 × 1080 comparison marks had identical coordinates, band, weather, visibility, scale and camera. The full seed inventories now include 107 addresses each. Population extremes are provisional counts of non-floor and non-landform occupants on sites with actual worn sand. The seed 65 flat pan at 1,14 has 23, the dense barrens at 2,18 have 240. The comparable seed 777 pair is 11,18 and 18,15.

Self-review. The doubled lane and passing loop survive the camera. The repeated grit is stronger than the wheels. The street reads as the same gravel road, too straight at its dressed edge. The two long dune bands are lost in short bright ripples. Salt has a pale diagonal but the broken end points at the traveler like an arrow. In the barrens small pebble marks still compete with the rocks. The brine edges read in the right locations but the chalk bars repeat. Keep the world registration and test the second massing pass with fewer granular marks, larger connected salt fields and broader light. No new physical landmark.
