# How to check the contact

[Matched hits before](../Before/west/RealTime.mp4) · [Matched hits after](../After/west/RealTime.mp4) · [Paid turns](../Field/README.md) · [Wet pursuit](../Water/README.md)

Watch for the animal that actually made the roll. It should lead with the hitting part, clear the traveler as the traveler straightens, leave neighboring bodies intact and return to its own posture. Armor, a failed attack and a grip can have distinct results even when the traveler's HP stays unchanged.

## What the recordings establish

The [control study](Controlled/README.md) matches **126 pairs**. Each take shows a real combat resolution in a staged encounter at normal zoom. This isolates the drawing and event timing. Both sides agree on 608 normalized combat records, 798 event payloads, final HP, energy and world tick. The study holds the turn in place. The [separate input runs](../Field/README.md) let the world advance and allow different combat rolls. The player in the control films is `5e65468bc`. The field control is `92f30a11b`, with the same game code. The main candidate is `656bd1f33`, called AR4. The final water correction in `0f433d7c3`, AR5, got a separate build, fresh river encounters, a separate load test and the final performance comparison. The 126 pairs were not repeated on AR5.

| Real-time candidate | Encounters | Setup |
| --- | ---: | --- |
| [W](../After/west/RealTime.mp4) · [NW](../After/nw/RealTime.mp4) · [N](../After/north/RealTime.mp4) · [NE](../After/ne/RealTime.mp4) · [E](../After/east/RealTime.mp4) · [SE](../After/se/RealTime.mp4) · [S](../After/south/RealTime.mp4) · [SW](../After/sw/RealTime.mp4) | 40 | All five from eight sides on a hit. The direction denotes travel toward the target. |
| [W](../After/miss-west/RealTime.mp4) · [NW](../After/miss-nw/RealTime.mp4) · [N](../After/miss-north/RealTime.mp4) · [NE](../After/miss-ne/RealTime.mp4) · [E](../After/miss-east/RealTime.mp4) · [SE](../After/miss-se/RealTime.mp4) · [S](../After/miss-south/RealTime.mp4) · [SW](../After/miss-sw/RealTime.mp4) | 40 | Same directions on a miss. Look for a gap and the mark beneath the traveler. |
| [River](../After/river/RealTime.mp4) · [Bank](../After/bank/RealTime.mp4) · [Ripple](../After/ripple/RealTime.mp4) · [Reed](../After/reed/RealTime.mp4) | 16 | Four fallback grazer controls in 16.13.0 stay letters. The others show the field grazer and marsh frog at night and the common frog by day. |
| [Meadow](../After/meadow/RealTime.mp4) · [Croft](../After/croft/RealTime.mp4) | 8 | The common grazer in 12.11.0. |
| [Left](../After/stop-west/RealTime.mp4) · [Right](../After/stop-east/RealTime.mp4) | 10 | Armor stops. Four mix a stopped blow with a miss in either order. |
| [5890](../After/haze/RealTime.mp4) · [6000](../After/half/RealTime.mp4) · [6110](../After/amber/RealTime.mp4) | 12 | The grazer and frog at three twilight levels. |

Each of the 27 shots has a matching folder in [Before](../Before) and [After](../After). The 1280 × 800 films preserve the presentation intervals within each take. Each attack starts at zero-based sample 18 of 92. In the shot index, `bodyFrame`, `restFrame` and `idleFrame` refer to the traveler. The first change on the animal can be an idle. Use the [submitted crops](Controlled/Submitted.csv) for the animal's attack, offsets and first standing sample. The four glyph controls have no such sheet. The remaining 122 cover all five windows after one [west repeat](../Retakes/west-2/RealTime.mp4) recovered the missing Riverwarden press. Earlier animals remain in repeats to preserve the roll sequence.

## What can get in the way

- [Corners](Corners/README.md) adds ten matched tests. The open jaw or hand fits between vacant cells. A Glasspane Frog or Scorpion in the way calls for the folded drawing. In 196 occupied attack samples the projected solid pixels never overlap the bystander. They touch edges in 50. One frog take omitted the press and gather. The [repeat](../Crowds/tight-se-2/RealTime.mp4) shows both. Fog also selects the short shape in the edit-mode fixture.
- [Hands](../Hands/README.md) adds eight two-fist cases. A stun changes the defense before the next roll. A single picture can combine two different results. The two actual rolls matter more than the total damage.
- [Above the hood](Hood/README.md) compares 15 HUD sequences. The southward frog dealt two damage even without a floating number. The hand and coat also compete for those pixels.
- [Saves](Saves/README.md) covers 50 version 9 loads with 2,462 samples. The [AR5 comparison](../Water/Loads.csv) adds seven distinct loads and 386 samples. All tested holds restore the body at rest with no replay. The first AR4 pond sequence stalled before writing a slot. The failed setup remains in the record.

## Source and tests

[Attack atlas](Atlas.png) · [Preserved assets](Controlled/Art.csv) · [Runs](Tests/Runs.csv) · [Named results](Tests/Results.csv) · [Film manifest](Video.csv)

The checked-in 928 × 288 atlas adds native attack crops. The five bodies, nine idle sheets, four context sheets and accompanying files in the 39-file check match A14 `e9de244d3` byte for byte. This includes the camera-facing Gin Frog and the gecko’s original angled drawing. The checker also tests the endpoints of all 90 action rows across the nine regional sheets. The native texture sizes and import settings are preserved. No experimental enlarged creatures are used.

| Unity 6000.3.4f1 | Passed | Failed | Skipped | Inconclusive |
| --- | ---: | ---: | ---: | ---: |
| AR2 focused | 156 | 0 | 0 | 0 |
| Original content fixture at `c2bdd13ec` | 3 | 1 | 0 | 0 |
| AR3 broad | 2,159 | 3 | 1 | 0 |
| AR4 broad with fixture correction `4e989bb3d` | 2,161 | 1 | 1 | 0 |
| AR5 focused with tests `6f850e1a6` | 177 | 0 | 0 | 0 |

Two of the three AR3 failures expected a day row while the test clock selected a twilight palette. The fixture now sets day after paint setup. There is separate twilight coverage. The remaining [content assertion](Population/README.md) expects 48 natural weapons. The original pilot already had 54. No recipe or population change was made. The skipped warm allocation test needs a functioning counter, so zero allocation remains unverified. AR5 focused coverage includes the actual water coating, motion, loss of the coat before drying, an unrelated blue effect and the old variant. The broad run predates the wet correction.

## Editable sources

In the pilot checkout, the three files in `Tools/Live16x24/Wildlife/Profiles` that draw this set are `graze.py`, `pool.py` and `pounce.py`. Use `python3 -B Tools/Live16x24/Wildlife/Profiles/render.py --check` at the repository root to compare generated pixels with the versioned assets. The output for A is `Assets/Resources/Sprites/Live16x24/WildlifeProfiles/wildlife_followthrough.png`. The copies of the drawing routines in Studies belong to particular alternatives.

In `Assets/Scripts/Presentation/Rendering`, `WildlifeStrikeArt.cs` maps the actual resting sprite to its row. `EnvironmentSpriteRenderer.WildlifeStrikes.cs` follows the action and the free corner. `EnvironmentSpriteRenderer.Afflictions.cs` resolves interruption and status changes. A stunned animal holds its body, loses the interrupted counter and repaints on recovery. The two catalogs keep the native art restricted to the correct owner and allowed tint. The summit shader eases the cloud at the gecko's head and tail only when the visible owner has been recorded. The neighboring samples use the visibility mask. This costs additional texture reads in the active summit branch. No direct GPU time was measured.

## Frame budget

[Day runs](Timing/README.md) · [Sunset runs](Sunset/README.md) · [Repeated steps](Travel.csv) · [Step checker](travel.py)

The goal is 16.67 ms per frame. None of the daytime runs holds that limit on every frame. All measurements use standalone players without video recording. The attack route fixes world seed 65, camera, roll order, population and weather between builds. It runs at 1280 × 800, normal zoom. The separate 1920 × 1080 route checks movement, repaints, combat and quiet scenes. Its logs verify the route, active view counts, positions and clock. They cannot establish identical weather or all resident identities. The full results give each frame count, p95, p99, maximum, launch order, focus evidence and budget misses.

| Day series | Before · frames / p95 / p99 / late | AR5 · frames / p95 / p99 / late |
| --- | --- | --- |
| West 1 | 880 / 10.52 / 12.15 / 3 | 846 / 13.04 / 14.49 / 3 |
| West 2 | 871 / 12.05 / 13.63 / 6 | 817 / 13.22 / 15.16 / 4 |
| West 3, AR5 first | 883 / 10.08 / 12.90 / 4 | 897 / 9.01 / 10.55 / 3 |
| Full route 1 | 5,307 / 11.59 / 23.57 / 86 | 5,192 / 13.09 / 16.84 / 65 |
| Full route 2, AR5 first | 5,302 / 12.01 / 24.36 / 79 | 5,276 / 12.01 / 24.50 / 77 |

The first two west runs had higher p95 on AR5. The order reversed in the third run, as did the difference. The first attack on the grazer took 25.53, 42.46 and 33.15 ms in AR5. On the control it took 32.92, 41.66 and 39.68 ms. On the longer route, the first direct melee took 41.34 and 41.89 ms on AR5 against 37.59 and 32.56. That repeated slow start needs a separate measure of the combat resolver and first draw. Later traffic and launch order can obscure it.

Of 80 walk and wade steps, 69 exceeded budget in the control and 66 in AR5. No movement step registered attack resolution time. Excluding the first steps, the AR5 medians for zone work ranged from 10.27 to 14.77 ms, with the actor timer under 0.08 ms. The measurements overlap. Check the zone and environment work before cutting anything visible from an attack. All 40 forced repaints in each build took over budget. The test deliberately redraws the entire scene. Normal travel uses incremental updates.

The sunset control opened at 16.51 and 15.87 ms. AR5 opened at 52.50 and 24.78 ms. The slow first frame persisted when launch order changed. In the reverse pair the nested attack timer was 10.99 versus 10.98 ms. Investigate first use outside that timer. The p95 increase did not repeat. A Git upload ran during the extra sunset pair, so use it as a diagnostic and repeat on a quiet system before attributing a cost to the art. Day, standard and the first sunset pair finished before that upload.

## Did the incremental repaint match a forced repaint?

[First pair](Paint1/README.md) · [Reverse pair](Paint2/README.md) · [Failed control](ControlFailure.txt) · [Within-build checker](paint.py)

Each player moves through the same 20 wades, 20 walks, 12 doors and 16 group steps. On each step the observer compares the submitted cells with a full redraw of the same state. It checks the sprite or animated tile identity, color and transform in each included layer. The standard paint reporter passed both AR5 attempts with zero mismatches in 2,312,000 and 2,572,000 cells.

The control passed its first run in 2,576,000 cells. On the reverse run the control had **one mismatch in 2,536,000 cells**. At wade step 10 the environment cell at x 3, zone y 16 kept the same sprite and color, but the two small transforms differed. The vertical scales were 1.00000727 and 0.999994. The reporter correctly rejected this run. The full sequence of 68 checks is retained in the failed control record. The fresh control passed in 2,516,000 cells. The cause of the mismatch is unresolved.

**Neither pair has identical layer coverage across builds.** The layer count grew from 17 to 19 at step 3 in the first control and stayed at 17 throughout the first AR5 run. On the reverse pair it rose at step 4 on AR5 and step 18 on the fresh control. The counts differ on 66 and 14 steps respectively. Both collectors flag the discrepancy even though coordinates and ticks agree.

Run `python3 -B paint.py` from this directory to check the four successful within-build reports against their archived markers, sampled positions and official totals. The stricter `recheck.py` in each paint folder reconstructs the same tables and exits with an unmatched scene warning by design. Keep that warning. Cross-build paint equivalence and the identities of the two additional layers are unverified. For the next pass record the layer names and creation step in a separate diagnostic build. The frame times above were measured independently with no paint comparison.
