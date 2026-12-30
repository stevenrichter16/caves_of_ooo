# W13 Scorpion · second study

At native size the player should see two open pincers, a low pair of eyes and a venom hook suspended over bare sand. When the animal cleans its sting, the point should touch its own hind foot. A strike or loose drop would imply a combat event.

[Native lineup](01.png) · [Unlabeled poses](04.png) · [One gesture at a time](05.gif) · [Five standing cels](Stand.gif) · [All ten at 12 Hz](Motion.gif) · [Quarter speed](Slow.gif) · [Earlier and revised poses](Poses.png)

## Choosing the shape

[Three designs and the revision](Designs.png) · [Native comparison](06.png) · [Native value checks](07.png) · [Shape and sand](Values.png) · [Player spacing](Contacts.png)

The original narrow hook and flat abdomen led two first reads toward a crab or beetle. The pale point could be mistaken for an eye. Six concept silhouettes informed three native redraws. The diagonal draws on the first, second and fifth sketches. The side view tests the third and sixth. The upright view develops the fourth.

- **A, diagonal.** Both hands are visible. In the first drawing the crowded knees and the front plates ran together.
- **B, side.** The open curve reads at a glance, but the hands can resemble one large beak.
- **C, upright.** The two notches read well. The narrow tail and even spacing make it look more like a lobster.

The revision keeps A's curve and C's broad claws. First I opened the gap under the point. Then I grouped the dark joints, copper plates and lit ridges. The final pass separated the legs, narrowed the bright tip and reserved the palest ink for the level eyes. Both new independent AI first reads identified a scorpion and placed the face low. The facing and small motions were less certain. This is a candidate for user review.

## Three ways to clean a sting

[Native trials](02.png) · [Two cycles](03.gif) · [Marked frames](Trials.png) · [Three motion corrections](Changes.gif)

A low sweep closed the space above the planted heel. A high foot against a still tip preserved the arch but made the contact hard to see. The chosen third take raises a broad pad and moves the dark point across it twice. A full clear row opens between the passes. The claw on the other side braces.

## Timing

Frames start at zero. Each 36-frame idle lasts three seconds. The middle column gives the first changed frame and the first frame of the final rest.

| Gesture | Start / rest | Action |
| --- | --- | --- |
| Stinger polish | 02 / 33 | The point tracks x3 to x5 on F12–16 and F20–24. The foot clears it on F17–19. |
| Claw file | 02 / 32 | The left hook slides across the right edge on F10, F17 and F24. A notch remains above contact. |
| Sand rake | 02 / 31 | The fingers reach, pull and fold in turn. The longest pulls land on F08, F16 and F25. |
| Backplate stretch | 03 / 31 | Rear plates lift on F06. The chin lowers on F10 while both claw tips stay planted. |
| Shade the eyes | 03 / 32 | The palms form a brow. The eyes reopen under it on F15. |
| Listen through the sand | 02 / 32 | The head turns. The right palm lies flat on F10, rolls onto its edge on F16 and settles on F18. |
| Knee ripple | 02 / 31 | Eight knees peak every three frames from F05 through F26. The wave travels down the left and up the right. |
| Tail uncoils | 02 / 33 | The sting reaches left on F13 and sags on F19. The claws stay grounded. |
| Comb the foreleg | 03 / 32 | The outer foot stays at x14 through F08–22. The warm claw tip slides down two pixels twice. |
| Dust hollow | 02 / 31 | The knees fold and the plates overlap. The animal settles behind the claws on F14. |

The stand keeps 7 Hz and exposures `0 0 0 1 2 3 4 0 0 0 0 0 0`. All five cels use eyes at (5, 15) and (8, 15), ink `#afffff`, lid `#5a2429`. Every idle starts and ends with two exact copies of cel zero.

## Scope and limits

[Source checks and timing](Checks.json) cover 360 centered RGBA poses, 11–20 distinct draws per gesture, one connected opaque shape, a connected blade and the visible landmarks. All 360 leave the leftmost column clear through y14. Both exported PNGs match the C2 source build byte for byte. Each saved GIF was decoded and the sprite regions checked at every intended exposure.

The knee ripple and foreleg comb remain small at 1×. The low fold reads most readily as a crouch. The far leg partly hides behind the tail. Sand movement, a venom drop, footprints and other persistent signs are absent.

The C2 images here are source comparisons. Sand placements use C1 captures of an empty cell in Overworld.16.13.0 at tick 3610, with the South-facing actor at (43, 12). Only the upper C1 row of Contacts shows the earlier live interaction outline. The C2 placements do not simulate lighting, dust or the rim. Live playback, adjacent outlines, HUD, interruptions, weather and performance require separate gameplay checks.
