# First look at the wildlife

At ordinary zoom each creature should be identifiable by its posture and the part that leads the action. Keep the original native bodies, including the approved grazer ridge. This initial pass uses the **source**, without cast shadows, environment, labels or playback timing. The two batch reviews will judge the live game separately.

![Unlabeled cast in a scrambled order at one source pixel per pixel](rest.png)

![Twelve samples per action in the same order](motion.png)

A fresh agent saw the first image before the second, with no design brief or access to the project. These are its first impressions, abridged. The two most useful confusions were “White goose rears up, stretches neck and opens beak” and “Couldn't tell if chasing or emitting it.” A still sequence cannot establish how long a pose reads.

| Row | Revealed subject | Unaided rest impression | Unaided motion impression | What enlargement clarified |
| --- | --- | --- | --- | --- |
| 1 | W06 | White chicken or sheep, right | Goose honking or spraying blue marks | Rest has four legs. Howl still doubtful |
| 2 | W10 | Green frog, frontal | Spider spins web around itself | Short legs at rest |
| 3 | W03 | Pale green moth, forward or up | Frog pulses a glowing yellow belly | Arch resembled wings |
| 4 | W07 | Squirrel or fox, left | Flapping or flattening into flight | Appears to peck at a grain |
| 5 | W01 | Boar or capybara, left | Snout dips and scatters flecks | Eating or tugging stalk |
| 6 | W05 | Blue rabbit or bird, right | Crouch, speck above left | Light still disconnected from tail |
| 7 | W09 | Bat, frontal | Folds and flips or lifts | Red eyes below clarified inversion |
| 8 | W04 | Caterpillar or lizard, left | Worm or snake opens mouth or bites | Pale drip visible |
| 9 | W08 | Cream moth, frontal | Sheds yellow dust | Read held |
| 10 | W02 | Bird or mouse, right | Long-tailed mouse bounds and lands | Read held |

The observations apply to this one viewer and these samples (frames 0, 5, 8, 11, 14, 17, 20, 23, 26, 30, 33, 35). Source revision `c2bdd13ecbe874cb560cbcd47f0401ed2c538fde` reproduced all 15 PNGs and the manifest byte for byte with Python 3.12.12 and Pillow 12.1.1. The isolated Unity 6000.3.4f1 EditMode baseline matched 37 cases under `FlatPixelSoddenTravelTests\.(WildIdles|Wildlife)`, all passed, no compile errors. A separate comparison with the static grazer found one missing opaque pixel at (12,22) in the padded drawing. The existing seam test compares the atlas with itself.

## Unity baseline

[Batch A, 150 seconds](../A/Before.mp4) · [Batch B, 150 seconds](../B/Before.mp4)

Each video follows the order in the [queue](../../../ART-PRODUCTION-BACKLOG.md) and [behavior list](../../../../Tools/Live16x24/Wildlife/behaviors.json). All ten archived camera marks worked at seed 65, tick 3610 and the automatic 1× camera in the 1280×800 Flat16x24 Mac player. These are staged encounters. The player entered the five real habitats with the HUD visible and an isolated save root. A fresh instance of each blueprint stood three cells east of the player. The Riverwarden's tile passed the renderer's shallows check. The two Sodden subjects and two Grovelands subjects saw rain. The Stump's drifting dust crosses the smaller animals.

Each animal cycled `WildlifeStudy=11` once. A capture probe read the submitted overlay at the end of each successive 12 Hz body step. Both silent videos contain 1,800 frames. Each of the 3,600 logged poses had the expected sheet and index in sequence, the same clock tick and the original actor cell and zone entity version. Removal followed clearing the study property. The sample strips below show the independent single-gesture pass at rest, frames 8, 14, 18, 24 and the end of the loop.

![Five rows from the first group at normal zoom](A.png)

![Five rows from the second group at normal zoom](B.png)

| ID | First finding in play | What to retest |
| --- | --- | --- |
| W01 | The muzzle lowers but the green plant disappears on pasture, then reappears at the mouth. The Field bird clips above the atlas. | Show the strain through the stem and keep the visit in frame. |
| W02 | The hunter clears the row. Its two front limbs and chin merge in the descent, then the toes slide. | Show a paw-led landing and step back. |
| W03 | At frames 8–10 the amber sac replaces the face and legs in the rain. | Show pressure under the chin with a stable eye line. |
| W04 | At 1m34s the dive leaves a bright surface streak where an occupied tile should read. The gape shows a red flash. The young cross the adult eye. | Preserve a recognizable snout and plated brow. Distinguish an opening jaw and a sheltering jaw from a strike. |
| W05 | A tiny insect moves above a dark block in drifting dust. | Give the tail a tapered moving tip, still attached at the hip. |
| W06 | The lifted head and stretched pale neck recall a goose. | Restore a canine muzzle, ears and braced forequarters through the howl. |
| W07 | The dust stripe takes out the beak and seeds around frames 14–24. | Show the seeds leave the hooked bill and settle. |
| W08 | The barred wings and darker abdomen stay visible behind the falling warm specks, even in rain. | Check the local and common moth against all ten rows before retaining. |
| W09 | The tips of the feet outshine the inverted head over tan litter. | Keep the head and grip separate through the turn. |
| W10 | A silver circle forms around a vibrating body like a targeting marker. | Trace the thread from the working legs. Check the prey bundle for a false drop. |

**Order.** Tackle W04's threat visibility first within A. Keep the camera order for playback. The staged marks do not measure encounter frequency.

**Technical checkpoint.** The expanded baseline suite exposed a missing foreleg pixel and two stale returns from fog (cell repaint and full repaint). `659ca2f72` restored the common grazer crop and checked previous observers after visibility refresh. The 60 focused Unity tests passed with zero compiler errors, skips or inconclusive results. They compare the submitted resting sprite, exercise each of the 15 sheets for two consecutive cycles and check serialized actor data and real feeding. The new visibility test also requires the uninterrupted mid-gesture pose to survive a visible repaint. The before videos above still show the original commit.
