# Wildlife A · Contact briefs

These are direction proposals for actual adjacent attacks. They add no attacks, weapon parts, powers or combat rules. The five existing blueprints come from `Assets/Resources/Content/Blueprints/Objects.json`. The direction and trigger come from `CombatSystem.cs`, where the attack event precedes hit resolution. In the absence of a held melee weapon, only a creature with the opt-in tag uses its body weapon on the body-aware path. Preserve every existing simulation outcome.

## What the supplied blocks showed

[Key poses at 24 Hz](Attack-Reading.png) · [Measured landmarks](trace.csv)

The [original comparison](Attack-Blocks.png) contains three rows each for the hunter, caiman and gecko. This is an informed review of the source frames. Body names and row groups were known. The target, attack event and game lighting are absent.

- **Furrowstalker, second take.** A crouch at frame 1 develops into a clear pale wedge in flight at frame 3. The tip reaches x30 at frame 4. Keep the leap and ease the sudden tail drop at the top of the arc. The lower lip and front foot need a dark separator.
- **Riverwarden, second take for the jaws, first for the base.** The open red wedge reads best in frames 2–3 of take 2, followed by the closing teeth. The bottom contour of both the caiman and hunter in take 2 follows exactly y23, 24, 22, 20, 21 and 22 during frames 0–5. Sharing the leap makes the heavy ambusher look airborne. Keep the hinge low over take 1’s flatter stance. Delay the blink beyond closure.
- **Pricklebrow, third take.** The throat swells beneath the raised brow in frames 1–2. The sharp drop in frames 3–5 keeps the lowest pixels at y23. In every take of the gecko and caiman, the eye glint disappears on frame 5, about 208 ms in. A later blink and a narrow dark split above the amber bib would help the gecko’s bite read independently of its head movement.

The frame trace measures the lowest visible opaque row, the leading x extent and the presence of the original eye color on each native tile. Keeping a constant bottom row alone cannot prove planted toes. Compare individual ankle positions against a stationary landmark on the ground.

## The working end of each body

All landmarks below use the top-left origin of the 32 × 32 source frame. Reflect x with 31 − x. For a side target, use the actual visible contour of the neighboring body. A normal adjacent cell center lies 16 native pixels away. A 3-pixel gesture can stop short of a narrow body. Confirm that the leading edge reaches the intended point before adding secondary movement. A miss must finish without a held contact or an invented target reaction.

| Creature | Authored support and contact | Proposed gesture |
| --- | --- | --- |
| W01 Reedback Grazer | Common left muzzle (8,19–20), rear hooves at x18–21, y24. Field right lip (23,17–19), near rear hoof at x9–11, y25. | For an actual unarmed action, bend the foreknees and take weight onto the hind heels. Lower the blunt snout under the reed crest. Drive the shoulder through a short shove, then lift the chin clear before unbending the knees. The tall reeds trail the movement. Never use them as horns. |
| W02 Furrowstalker | Eye (19,16), nose (23,18), lower lip (21,19), rear foot at x12–13, y23. Natural attack 1d4. | A tight jaw strike. Plant the rear foot, flatten the brush and draw the muzzle one pixel back. Let the cream jaw separate under the dark brow. Extend the shoulder, snap the jaw shut at the target’s near edge, release and replace the forepaw. Keep one dark pixel between paw and jaw on approach. |
| W03 Gin Frog | Profile proposal only. Common chin at y17, front hand x18–22 at y22. Marsh chin at y19 and hand x18–22 at y26. | For a real unarmed action only, compress the folded rear leg, lift one near hand, then push off low. A spread palm checks the near edge of the target. Replace that palm first and let the body settle over it. Keep the mouth closed and the throat small. Stay silent. |
| W04 Riverwarden | Eye (15–16,15), long tooth row from (9,19), lower jaw from (8,21), hinge near (15,20). Natural attack 2d6, possible grapple. | Lower the armored shoulder behind a steady eye. Open one dark wedge from the hinge. Extend the snout low with the body still partly in the shallows. Close around the ankle and release on an ordinary bite. On an actual seize, hand the contact to the existing grip display once. |
| W05 Pricklebrow Gecko | Eye (20,14), nose (23,15), amber bib (19–21,17), planted rear pad x15–17, y23. Natural attack 1d3. | A short defensive nip. Flare the spines over a fixed eye, spread the elbows, then dart the head forward one beat before the chest. Compress the bib as the jaws close, spring the snout back, then fold the elbows. The tail counterbalances low behind the planted pad. |

W01 and W03 are passive and lack the body weapon tag. These are defensive treatments for any unarmed event the simulation actually emits. In particular the frog has no configured venom, attacking tongue or audible call. The working end proposed for W05 is an artistic reading of its hunting anatomy. Its blueprint gives damage without a named tooth or claw. The spines identify the creature and its colony alarm.

## Performance alternatives to test

A first sketch is useful only if its contact still reads without particles, sound or shake. Compare each proposed main gesture above to two other balances. These alternatives describe proposed comparisons. They are separate from the supplied source blocks above.

| Creature | Second performance | Third performance | What to reject |
| --- | --- | --- | --- |
| W01 | Plant both forefeet and swing the cheek sideways from the neck. | Stagger the hooves, lower one shoulder and lean into the target. | A high muzzle or paw that reads as grazing or a scratch. |
| W02 | Launch with the nearer paw lifted, then nip low as it falls. | Slip under the target and snap upward from a planted front foot. | A lifted tail leading the eye backward, a step into a new cell or a second apparent attack. |
| W03 | Brace the near palm and shove with both shoulders from a crouch. | Open one forearm outward, swat and fold back over the hand. | A projected tongue, a visible blast or a leap that lands in another cell. |
| W04 | Swing the lower jaw up beneath the foot from a stationary upper jaw. | Turn from the shoulder, catch across the shins and draw the chin back. | Two sets of teeth, an early grip on a miss or a drag before movement resolves. |
| W05 | Plant the near palm and whip the head sideways under the brow. | Load both elbows, spring up from the litter and bite down on release. | A weaponized eye spine, a detached pale toe or a bright tail passing as the head. |

## Existing timing and continuity

The renderer already has an independent Riverwarden hold. `FlatThreatCueLayer.Attacks.cs` computes the low jaw at target center + (0,5) − 3 × normalized direction and closes it over 160 ms. `FlatThreatCueLayer.cs` keeps a confirmed grip between turns and after load. Once the grip owns the victim, prevent a second jaw and a second lunge. The haul and drowning cues belong to their resolved events. Do not apply player weapon timing to these animals by assumption.

Verify both left and right with the same target and light. Step through the frame before contact, the actual impact, the release and the next resting drawing. Check hits, misses, actual grapples, a broken grip, loss of visibility, lethal damage, replacement and movement. Time the approach and return against the event and the game’s reaction. If the simulation has already resolved damage before the visual arrives, avoid adding a long windup that puts the victim’s motion first. No runtime performance or hit synchronization is claimed in this study.

## Retest of the revised rows

[Before and after](Retest.png) · [Revised source poses](retest/Blocks.png) · [Revised measurements](retest/trace.csv)

In a second offline export, the hunter’s second take preserved the lifted brush as its nose reached x30. The caiman’s first take adopted the larger gape and a lower support. Its lowest contour stayed on y23 for all twelve samples. The caiman and gecko kept the eye glint through frame 5 and blinked at frame 8. The gecko’s third take changed one jaw pixel at (24,13) on frame 3, and the action still resembles a headbutt. Try a two-pixel lower lip visible beneath an open gap immediately before closure, then compare against the occupied target in both directions.

## Gecko cheek study

[Native rows](Lip.png) · [7× inspection](Lip7.png)

Read the five columns as frames 1–5 of gecko take 3. The first row is the revised source. The second adds two pink pixels on the approach, and the third adds a blue lower jaw beneath them. The pink alone joins the amber throat. The blue ledge makes the jaw clearer at 7× but can resemble an object in the mouth at native size. Hold both as studies and retest the moving gap on a real target before selecting either.
