# Wildlife C · Player verification

[Comparison](Comparison.mp4) · [Unforced sightings](Sheets/Residents.png) · [Traveler contact](Studies/C4/Adjacent.png) · [Visibility](Sheets/Return.png) · [Injury](Sheets/Hurt.png) · [Quality assessment](README.md)

## Reproduce the recordings

Use the original Batch C control `3604e522cd878b37183da37f2d752b48857f163e` or the C4 player `79e8bd43e48e7b0264b8b55f60feb5e3d00f3287` in a separate [verification clone](../../../../Tools/CloneVerification/README.md). C4 includes the earlier A and B work. The before film shows what these five residents actually did before they had an idle set. The Scorpion already had five standing frames. Blinks, clouds, rain, grass and the traveler continue to move.

The standalone player used Unity 6000.3.4f1, Metal on an Apple M5, 1280×800, quality 5, vSync 1, Flat16x24 at scale 1. Work only in an isolated save. Start with seed 65, set the clock to 3610, place the traveler at the camera mark and put the selected animal three cells east. Prefix each zone with `Overworld.` The first two full films use the same route and topmost animal at those marks. The matched records include the population, sorted residents, zone, player, position, logical South facing, positive horizontal transform, lighting and rain state. Atmospheric motion runs in real time and can differ between frames of two takes.

| Subject | Zone | Traveler | Actor | Screen center | Population | C4 sheet |
| --- | --- | --- | --- | --- | ---: | --- |
| W11 | 11.3.0 | 14,12 | 17,12 | 280,340 | 2,317 | Viper-Field |
| W12 | 2.3.0 | 39,11 | 42,11 | 518,316 | 2,274 | SariSnake |
| W13 | 16.13.0 | 40,12 | 43,12 | 518,340 | 2,190 | Scorpion |
| W14 | 11.3.0 | 23,14 | 26,14 | 424,388 | 2,317 | Magpie |
| W15 | 16.8.0 | 33,6 | 36,6 | 518,196 | 2,709 | Reedfrog-Marsh |

[Before](Before.mp4) and [after](After.mp4) are full-screen silent captures. For the C4 film, integer property `WildlifeStudy=11` runs all ten actions. Values 1–10 repeat one action in the focused clips. Clear the property after each staged sequence. Ordinary play leaves it unset. The baseline has no gesture sheet for these actors. Each film shows one render per 12 Hz pose for 360 consecutive steps per animal. The [paired film](Comparison.mp4) uses lossless crops as input and includes native-size copies. The video plays each sample once for 1/12 second. The capture interval is unsuitable for benchmarking.

The control uses four complete animal takes from the third recording and one whole Reedfrog take from the second. Unusable takes skipped body steps. C4 supplied all five animals in a single run. The two incomplete alternate-body clips in C3 were excluded. C4 re-recorded all [five alternate bodies](Variants.mp4) for another 1,800 consecutive poses. The olive Viper on sand, striped Sari in grass and common Reedfrog on the summit are staged stress cases. The other two are the field Viper and marsh Reedfrog at tick 9010. Any close study uses the same native drawings. No experimental high-resolution body enters play.

## What the player did without a study setting

Each link below opens the full arrival with the HUD visible. The [contact sheet](Sheets/Residents.png) shows arrival, onset, the middle of the selected movement and the return. Each animal was already present. The first sampled idle occupied exactly 36 consecutive steps and ended on the same cell at the original tick with the study key absent.

| Resident | Zone | Traveler | Animal | First action | Steps before onset | In motion |
| --- | --- | --- | --- | --- | ---: | --- |
| [Viper](Sheets/Residents/W11.png) | 11.3.0 | 14,12 | 8,19 | Dust the jaw | 26 | [Frame](Sheets/Residents/W11-middle.png) |
| [Sari Snake](Sheets/Residents/W12.png) | 2.3.0 | 39,11 | 43,7 | Mantle the jaw | 67 | [Frame](Sheets/Residents/W12-middle.png) |
| [Scorpion](Sheets/Residents/W13.png) | 16.13.0 | 18,9 | 15,8 | Comb the foreleg | 64 | [Frame](Sheets/Residents/W13-middle.png) |
| [Magpie](Sheets/Residents/W14.png) | 11.3.0 | 23,14 | 17,18 | Cheek scratch | 61 | [Frame](Sheets/Residents/W14-middle.png) |
| [Reedfrog](Sheets/Residents/W15.png) | 16.8.0 | 29,6 | 23,0 | Split blink | 54 | [Frame](Sheets/Residents/W15-middle.png) |

## Visibility and interruption

- **Outline.** [Twenty-three adjacent recordings](Studies/C4/Adjacent.png) covered two 36-step repetitions each. A sampled outline comparison found zero stale, missing or unfinished rims across 1,633 new poses and 14,569 additional held renders. The [tongue strip](Studies/C4/Hood.png) confirms a ground column between rim and hood. The Magpie’s outline still occupies one ground pixel between toe and bill.
- **Sight.** [Each active third gesture](Sheets/Return.png) stayed at atlas index 89 across an ordinary refresh. A staged one-cell visibility loss removed the active frame. On redisclosure each restarted at 72, the opening of that gesture. Releasing study, swapping in a Sima Steward and emptying the cell all retired the old pose. This uses the current zone’s perception state. Reloading the zone is a separate check.
- **Wet bird.** [Day, dusk and night](Studies/C4/Wet.png) at ticks 3610, 6000 and 9010. Applying the existing wet state while the dry Magpie showed pose 17 selected the wet body. The first dry study pose was 0 in all three cases. Its original dry stand returned after release.
- **Injury.** [Five one-point wounds](Sheets/Hurt.png) occurred after eight observed samples. Each animal lost one hit point. Both the active animal and its origin showed no idle from sample 8 to 79. The Viper and Scorpion first moved at 32 after one paid wait. The Sari Snake, Magpie and Reedfrog first moved at 45 after two. Four pursued the player. The Reedfrog fled and kept its existing Idle state label. These are staged damage responses. They do not test every weapon contact.

## Assets and tests

[Independent technical review](Studies/C4/Technical.md) · [Manifest](../../../../Tools/Live16x24/Wildlife/behaviors.json) · [Generator](../../../../Tools/Live16x24/Wildlife/build.py) · [Native sheet](../../../../Assets/Resources/Sprites/Live16x24/Wildlife/SariSnake.png) · [Body selection](../../../../Assets/Scripts/Presentation/Rendering/FieldBehaviorArt.cs) · [Playback](../../../../Assets/Scripts/Presentation/Rendering/EnvironmentSpriteRenderer.Wildlife.cs) · [Edit Mode tests](../../../../Assets/Tests/EditMode/Presentation/Rendering/FlatPixelSoddenTravelTests.WildlifePilot.cs)

All 27 prior PNGs and the first 100 actions retain their pixels and order. C adds ten idle sheets and three stand assets. The 3,600 new poses fit the original 16×24 cell inside a 32×32 transparent frame with center pivot, 16 pixels per unit and 18 columns. Import uses Point, Clamp, no mipmaps and no compression. Reconstructed bodies match the opening and closing two frames for all 100 variant-action rows. The day and night masks match. The two additional lazily created twilight textures each require 1.40625 MiB of raw RGBA32 storage, plus cached slices. The game’s simulation, save format, AI, tick rules and spawn tables are unchanged.

| Edit Mode run | Passed | Failed | Skipped | Inconclusive |
| --- | ---: | ---: | ---: | ---: |
| C3 broad | 2,615 | 0 | 1 | 3 |
| C4 focused | 412 | 0 | 0 | 0 |
| C4 separate warmed checks | 114 | 0 | 0 | 0 |

These suites overlap. Do not add their counts. The C3 moving readout and three regional allocation tests could not calibrate their thread allocation counter. The separate C4 clone run used a positive-controlled GC event recorder for those paths. The focused candidate run covered idle, contact, lighting, cloud ownership, regional and standing-body cases. It did not rerun every C3 case.

Both the control and candidate standalone logs include thread finalization and ComputeBuffer disposal warnings at shutdown. The managed tests do not establish native memory behavior. No candidate-specific cause was identified. Sheet recognition checks texture name, geometry and cell. An externally supplied texture with the exact same name and layout was outside the test matrix.

## Ordinary intervals and regional playback

The study selector stayed off during five longer observations at the staged marks. Each 260-step window contained two different complete actions. All active poses and quiet intervals followed consecutive body steps. Quiet counts exclude the action itself.

| Subject | Initial quiet | First action | Quiet between | Second action | Closing samples |
| --- | ---: | --- | ---: | --- | ---: |
| Viper | 69 | Taste the breeze | 106 | Look behind | 13 |
| Sari Snake | 46 | Mantle the jaw | 123 | Under the chin | 19 |
| Scorpion | 45 | Listen through the sand | 98 | Sand rake | 45 |
| Magpie | 56 | Mud rake | 57 | One-eyed appraisal | 75 |
| Reedfrog | 68 | Split blink | 108 | Midge flick | 12 |

The [short pairs](InContext.mp4) include neighboring animals, changed light and actual traveler proximity. Ten crowded scenes gave 720 poses. Five at dusk and five at night gave 360 each. All returned to rest. Facing checks held each marked action at its middle pose in South, East, North and West. The player read all twenty requested directions and cleared each action at the same tick. The art keeps its authored orientation. These are not four separate directional sets.
