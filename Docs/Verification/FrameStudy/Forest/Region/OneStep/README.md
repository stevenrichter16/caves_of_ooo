# One step away

**B is the selected direction.** The game now uses the low outline. The
comparison below records the earlier alternatives. “Current” in those
captures means the starting point of the study.

At normal zoom, can you tell which of the eight cells touching your feet
contains something, even when a tree leans across two other cells? Look
first without a grid. Check the trunk, the anvil beside the hammer and
the stair landing. There should be nothing to notice on an empty path.

[Download the interactive comparison](OneStep.zip) and open OneStep.html
offline. [Watch the four runs together](OneStep.mp4) for the timing.
The stills come from the Unity player. Use ← and → for a step, 0 or A/B/C
for one view, Space to compare and G to check the answer. The optional
grid exists only in the viewer.

![Five situations at gameplay detail with the current game and three treatments](Highlights.png)

## Which treatment reads best?

| View | What the light follows | What to look for |
|---|---|---|
| Current | Selected visible subjects within two cells, including creatures, containers and equipment | The hammer already glows when there is a whole tile between you and it. The anvil does not. |
| A · Full outline | The existing mint contour on the eligible sprite | Easiest object to identify. On a group of bushes the highlighted leaves compete with the player. |
| **B · Low outline** | Strongest at the foot of the art, fading higher up | The trunk gives the direction even when its canopy overlaps your head. It keeps the scene quiet in a crowded hedge. |
| C · Facing edge | The part of the contour nearest the traveler | Effective on a continuous bank. A diagonal sliver is easy to miss against moving foliage. |

The [early sketches](Sketches.png) explored marks at the player and in the
surrounding space. The three playable alternatives use the existing outline
renderer and tint instead. The direction comes from the object itself. In
the archived study, choose B to see the selected treatment. The regular
game and the updated Grovelands guide both use it automatically.

## What the light means

- One horizontal, vertical or diagonal step from the occupied cell. Each
  study narrows the existing two-cell search for eligible subjects too, so
  a lit object has one spatial meaning. The ordinary underfoot ring stays.
  No change to targeting, interaction distance, combat or collision.
- Only visible, explored neighbors qualify. Count the real position, never
  the shadow, root spread, canopy or remembered art. A stair connection
  can change floors. A basket overhead stays dark from below.
- Exposed shore from dry ground, the nearest bank, the stair tread and
  portions of joined hedges get edges. Touching segments suppress internal
  seams. The old tree uses its central roots. Body motion takes priority
  over nearby static scenery. The cue waits for the foot to land.
- This is a position cue. A light says nothing about danger, the presence
  of a command or whether that cell is passable.

## Evidence and scope

There are 37 matched viewpoints in 17 scenes, with all four treatments
captured at each one. The viewer crops lossless frames at the game's
normal zoom. The [still trace](Stills.tsv) records the underlying contact
set, independent of whether a particular treatment paints the object.
The stair landing and red growth sequences share a route.
The player is real, fog is on and seed 65 is fixed. Repositioning at the
start of a sequence is for review. Movement within it uses normal inputs.

The 20.5-second movie enlarges the game by 2× with nearest-neighbor
sampling. Four separate runs agree at every one of 492 samples per mode
on position, layer, time, camera and adjacent objects. The clips cover
tools, old roots, hedge and a dark trail. The later stills and playable
build also refine the stair edge. Cell bits in each trace run NW, N, NE,
W, E, SW, S, SE from low to high. A dash means an empty result.

[Current trace](Motion-0.tsv) · [A](Motion-8.tsv) ·
[B](Motion-9.tsv) · [C](Motion-10.tsv)

**Study scope.** The comparison ran with separate saves. Its mode switch,
entry point and overlays stay outside the production player. The experiment
relies on available sprite silhouettes. Other biomes, glyph-only fallbacks
and every possible overlapping or multi-cell creature have yet to be
qualified. The regional frame measurements exclude the guide.
