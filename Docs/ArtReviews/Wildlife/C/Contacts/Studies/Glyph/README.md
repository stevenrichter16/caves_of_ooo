# The Magpie during stun

[Ten frames at 1×](Stun.png) · [3× inspection](Stun-close.png) · [Submitted drawings and messages](Stun.csv) · [Other shots checked](Coverage.csv)

At normal zoom the bird should keep its body and show the cyan stun cue. The traveler punches east at a generated Magpie in world 65, zone 11.3.0, at tick 3610. The animal occupies (17,18) beside the traveler at (16,18). The control is `706c8a3c6`, shot `CR0/paid-billfight`.

| Samples | What changed |
| --- | --- |
| 10–11 | The punch takes 2 HP and stuns the bird. It keeps 4 HP through the return strike. |
| 28–50 | The tile uses the melee contact surface. The visible owner is still Magpie 63294. |
| 51–67 | A turquoise b replaces the animal. The submitted texture is `Live16x24 World Glyph Fallback`, glyph 98. |
| 68–92 | The game reports the end of the stun on sample 68. The letter stays visible for 25 more samples, about 442 ms including sample 68. |
| 93 | The ordinary drawing returns as the Magpie strikes the traveler for 2 HP. |

The 42 letter samples span 742 ms. Weather was dry, the owner remained visible, and the log records no severance. An informed review found this instance in 18 field takes and 208 fixed shots. [Coverage](Coverage.csv) identifies all 20,984 frame records available for this check. Only this field take establishes the particular stun sequence.

## How the letter gets there

The Magpie blueprint supplies `b`. The stun supplies `&C` through `StunnedEffect.GetRenderColorOverride`. The highest priority color source reaches `FlatPixelWildFaunaCatalog.TryResolve`, which declines a noncanonical status tint unless it matches one of the existing exceptions. The field’s separate tucked wing requires Wet and `&B`. Releasing melee contact dirties the cell. The resulting glyph remains visible past the removal message. The capture contains no paint callback log to identify the precise refresh that restored the body.

A narrow correction could admit the canonical living Magpie during a valid, owned stun. Keep the existing color path through `PreserveRenderColorCue`. Check removal with no other cell change, the wet wing, an unrelated cyan effect, a hidden actor and a counter on the first eligible turn. A glyph cannot supply the attack sheet and watch required by `OnWildlifeAttack`. This control predates the new strike path.
