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
