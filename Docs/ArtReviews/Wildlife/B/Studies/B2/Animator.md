# B2 wildlife motion review

**Brief.** At normal zoom the seated hound should throw its muzzle up to call, the bill should shed two falling seeds, the moths should exchange height without fusing, the bat should catch and hang by its feet, and the spider should work silk with two legs while six support it. Look for confusion with panting, projectiles, a collision, a continuous roll or a flash above the abdomen.

Informed independent animator critique of `73434454cbdc643d1546875d2233e1eb926a1dc3`. No artwork changed or approved. Frame numbers are zero based within each three-second gesture at 12 Hz. Multiply f by 83.33 ms. The comparison reels play five columns together, originals above B2.

## Recognition

The staged howl, two separate drops, crossing dance and held inversion are clearer than their originals. The hound's front feet and the bat's eyes provide the best anchors. The spider now looks like a working animal, though the old wheel was easier to identify. The new wheel closes into a gray cap even in the dry Grove take `10wt`. Rain and drifting dust sometimes hide the smallest props. I would keep the principal motion in the first four and revise the wheel.

## Gameplay findings in priority order

1. **Nearby interaction outline falls behind.** In `B2/special/08ce.rgb` f17–20 the outline boxes the previous positions. At f18 there is an empty pocket under the rising moth. Of 40 sampled mint pixels, 40 match f17's outline and 9 match f18's. Across two loops 3,936 of 3,960 match the previous frame and 1,457 match the current one. `08le` f18 similarly gives 33 of 33 versus 8. The trailing edge is also visible on the bat's dive in `09me`. This is a display issue. Check the ordering of the body update and NearbyInteractionCues.Refresh, then sample every display refresh on f16–21 and both seams. These recordings sample the first end of frame on each 12 Hz step. They cannot establish the duration of the discrepancy. For reproduction, read uint8 RGB as 72 × 80 × 128 × 3, flip vertically, crop y24–55 and x72–103. Compare colors within ±6 of (105,147,124) to four-neighbor exterior edges at alpha ≥189 on the matching Grove sheet.
2. **Spinning Wheel.** The toe ends merge with the bright lines at f17–26, then the rim and spokes contract into a blob at f27–29. Keep the six planted legs. Open dark gaps around the hub, shorten the bright moving thread and let the inner winding fade before the rim. Of the separate `notes/spindle/lattice` studies I prefer source row 3, mode 2, for the gap above the abdomen and the toe contrast through f14–23. Row 2 keeps a bright streak across the hub and row 4 pulls attention left. Retest mode 2 in the rainy Grove and beside the player in `10ww`. Those studies are composites.
3. **Grove-only right feeler.** In Three Light Bars f8–18 and f26–30 the stem ends a pixel short of the body. At f14 it ends at (16,10), leaving y11 empty before the body at y12. One INK pixel at x16, y10 for f8–10, 17–18 and 26–27, or y11 for f11–16 and 28–30, reconnects all sixteen masks in memory. The base moth has no such break. The dark antenna is hard to see in rain, so the break is minor in play. Recheck the light bars and their stem at the same zoom after a fix.
4. **Crowd contacts.** In the sampled player-adjacent takes the dog dodges clear of the traveler on either side. The seeds fall between the bird and player, and the bat visibly hangs below the northern boots. The west filament in `10tw` and web rim in `10ww` come close to the player's upper outline. I see no body strike. The pale interaction border makes strands, seeds and the little visitor look individually selectable. Recheck with the outline synchronized before adjusting any paths. These shots do not establish clearance against every possible neighbor.

### Synchronized outline checks on source masks

For Courtship Spiral, the source bodies stay separate. Adding the predicted current-pose rim makes the two edged silhouettes touch or overlap in 16 of the 32 two-moth frames. At f18 their border masks share four pixels. Check whether the differently colored wings stay distinct at the closest pass.

A synchronized outline alone may still obscure the wheel. For f17–26 I counted transparent pixels between the first and last drawn pixels of each row in x8–23, y4–12. I then excluded those covered by the four-neighbor rim, assuming same-frame synchronization. The table gives mean clear pixels per pose. This measures gaps in masks only. The rim is translucent in play.

| Wheel | No rim | Current rim at alpha ≥189 | Hypothetical rim on opaque pixels only |
|---|---:|---:|---:|
| B2 | 31.3 | 0.4 | 21.8 |
| Study mode 2 | 40.4 | 3.5 | 26.9 |

The study's major threads have alpha 205 or 245. If the synchronized retest still fills the web, try excluding those threads from the rim just for this gesture. Keep the bright toes and other actors' outlines intact.

## All fifty beats

### W06 · BrittleHound

| Gesture | Motion read |
|---|---|
| Salt pan howl | Haunches settle f3–6, then the muzzle pitches up f8–12. The jaw opens f13, holds f14–17, closes briefly f19 and opens wide again f21–23. Front feet stay down. Jaw shuts f25, nose comes level f29, stand f34. Reads without breath marks. |
| Shed the crust | Shake begins f6, with a five-frame roll through head, shoulders and tail. Feet brace. Faint chips outlast the last shake through f33. Material is less clear than the shake. |
| Hind foot itch | Sit, lift the hind paw f6–9, fold the ear f13–14, 19–20 and 25, lower the paw f27–30. The synchronized ear makes the taps legible despite paw and cheek merging. |
| Play bow | Paws reach f7, chest drops f8–17 while tail waves. Snappy spring f20–25, settle f27–30. The abrupt chest rise fits the release. |
| Double back | Nose dips f6–10, faces us f13, looks back f15–23 and passes front again f25. The bent forward paw keeps the turn local. |
| Catch the sun | Chin lifts f8–10. The three glints move from head to back to tail around f14, 18, 21. Reads as basking, though the last glint is close to a pickup sparkle. |
| Heat pant | Low shoulders and a downward tongue peak f11–12, 20–21 and 30. Dust softens the tongue. The level muzzle separates it from the call. |
| Pick out a splinter | Mouth closes at the raised pad f10, 15 and 20. A fleck follows the head f22–24 and flies loose f25–32. Paw care reads better than the identity of the fleck. |
| Scorpion sidestep | Visitor enters f6. The dip f12–13 loads a backward hop, apex f16–17, landing f21, cautious step back f27–29. Short, clear avoidance. |
| Hollow in the salt | Three paw scrapes f3–18, chin rests on paws f19–28. Ear stirs f27 and leads the stand f29–33. Salt chips are subtle. |

### W07 · SimaSteward

| Gesture | Motion read |
|---|---|
| Map the dark | Three raised, opening bill beats around f7, 15, 24. Small expanding dots read as calls. Their precise purpose needs context. |
| Scatter seeds | Load f5–7 and f19–21. Seeds first separate at f8 and f22. First touches down f13, bounces f14, rests f15. Second grazes the near toe f25–26 and settles below it f27. Both fade by f35. The vertical arcs read as drops. Toe contact is brief and defensible. |
| Hover check | Crouch f4–5, spread f8–9, downstrokes f13, 20, 27. Toes extend f27 and land f28. Strong wing silhouettes carry the hover. |
| Head under wing | Bill turns across the chest f7–10 then disappears beneath coverts f11–25. Rounded shape opens in reverse. Feet stay put. |
| Loose feather | Wing lifts f5, 9, 13. Quill departs f10, rolls over the crown f14–18 and comes down near the toes f30–33. The head tracks it well. Dust can hide the quill. |
| Oil the flight feathers | Turns f5–7 and draws the bill along a wing, reaching farther f19–22, releases and returns f30–33. Looks like preening. |
| Crack a fruit | Bill reaches fruit f11. Fruit follows the upward pull, arcs free f20–23, returns f24. Small peel pieces fall f25–30. The toss and catch dominate the crack. |
| Follow the lantern | Pivot under the moving light f6–16, spring f17–25, land and look back f26–32. The visitor remains above the bill. |
| Tuck a twig | Bill closes at ground level f7–10. Claw adjusts f12–16. Presses f19–20 and f25–26 are clear, but pale twig and bill merge. Reads as pecking first. |
| Courtship steps | Four lateral hops peak f7, 14, 21, 28. Turns and lifted plume give them rhythm. Clear landings between steps. |

### W08 · GroveLanternMoth, Grove sheet

| Gesture | Motion read |
|---|---|
| Three Light Bars | Paired wing pulses and bright tips near f5, 14 and 26. Count of bars is secondary. Right feeler break detailed above. |
| Shed Lantern Dust | Wing shake f4–20, dust falls below the wing line and fades to f33. Wings and body stay legible in rain. No lasting ground signal. |
| Spore Chase | Banks right f5–10, passes under the bright mote f15–20 and turns back left f23–27. Mote merges with the wing around f7–9 and f24–28. The target reads as a light. Its spore identity is uncertain. |
| Sip of Dew | Proboscis starts f5, touches the falling droplet f6, coils it inward f14–22 then retracts. The dark stem is hard to follow against foliage despite correct contact. |
| Comb the Feelers | Alternating bent tips f6–8, 14–17 and 23–25. Clear grooming rhythm up close. Looks more like feeler waving at 1×. |
| Falling Leaf | High bank f5–10, rocking descent to f24–26 and recovery flaps f27–32. Continuous path with a clear low point. |
| Lantern Fold | Draws in f6–11, narrow profile and moving lights f12–24. Wings reopen f26–32. Distinct from loose falling dust. |
| Courtship Spiral | Visitor enters above f2. Main wings tuck f17–18 and rise past it f19. Two separate eight-connected masks persist f2–33 with at least one pixel of air, including f17–19. A crossing pair reads better than a complete orbit. See nearby outline defect. |
| Crosswind | Wind and lean agree f6–16. Body drifts right, banks back f19–25 and levels by f34. No sudden recenter. |
| False Eyes | Compress f4–7, open f8–11, hold paired eye marks to f25, return f26–28. The marks remain on the wings through the tilt. |

### W09 · CaveBat

| Gesture | Motion read |
|---|---|
| Echo Sweep | Two faint arcs expand down from the face beginning f3 and f16. Slight lift and ear motion support them. Over the stone they can read as ripples. |
| Ear Scratch | Tilts left and curls a claw up to the opposite ear f8–10, rubs f10–23, opens out f24–28. The paw is clearest when the eye shuts. |
| Roost Inversion | Climbs f2–5, rotates f6–9, catches f10, heels fixed f11–25. Face swings +2 then −1 pixel. Opens f24–25 and unwinds f26–31. All 36 frames retain two bright eyes on one connected animal. In the dark cave `09cv` the eyes carry the pose while the grip fades into shadow. A fast f26–27 release is credible. No explicit branch is drawn. |
| Midge Catch | Fly leads to lower right. Dive f9–12. At f12 fly center (18,19) is covered one diagonal pixel from muzzle (17,18). Bat follows through f13–16 and pulls up. Contact is credible, although brief. |
| Wing Blanket | Wings wrap f4–13, eyes shut during the narrow hold f13–22, then eyes reopen before wings. Clearly distinct from the upside-down roost. |
| Yawn | Gape grows f7–15, teeth above open throat through f20, shoulders sink and close f21–27. Dust softens the widest pose. |
| Barrel Roll | Short counter-bank to f4. Bright rim leads through vertical f13, inverted f18 and vertical f23. Small overshoot f29–33. No confusion with the held inversion. |
| Cave Drip | Bead falls f1–9. Ear bends and body collapses f9–12, then spray peels off during the shake f13–23. Weather obscures some spray. |
| Air Brake | Climbs f2–7, wings fold f8–12, dives and flares f13–16. Controlled lift back f20–29. The stop is clearer than the faint trails. |
| Check for Mites | Draws the opposite wing to the face f6–11, checks it with eyes shut, releases a tiny fleck most visible f27–29. At 1× reads as grooming. |

### W10 · GiantSpider

| Gesture | Motion read |
|---|---|
| Spinning Wheel | Rear toes rise f2–8 and rim forms f9–16. Feet brace. Web identity and working tips weaken f17–29, then clear by f34. See the proposed revision. |
| Silk Drop | Body rises f2–4, waits through f8, drops f9–16 and swings left f17–21. Alternating grips lead the climb. Legs spread f30–32. Tether stays connected despite similar rain streaks. |
| Snagged Foot | Right front loop tightens at f10–12 and f18–20. Foot springs free f24–25, silk recoils down, stance recovers f29–34. Two distinct pulls. |
| Tremor Test | Left toe draws a vertical strand inward at f11, 19 and 26. Traveling glints and repeated return give it tension. The nearby outline competes in `10tw`. |
| Bundle a Fly | Fly flaps above left shoulder f4–10, meets hind feet f11–12, rolls between them f13–25 and slips behind the abdomen f26–31. Clear capture, subtle wrapping. |
| Carry the Brood | Young climb in stages f2–14, back lowers under load f16 and young leave in sequence f20–32. Their pale backs can look like moving spots at 1×. |
| Brush the Eyes | Short alternating strokes meet the eyes f8–9, 13–14, 18–19, 23–24 and 28–29. The glint moves with each front toe. |
| Warning Arch | Body compresses f4, opens and lifts f8–10, holds paired fangs to f26 and lowers. Strong local threat display. No forward attack or neighboring hit. |
| Balloon Silk | Fan develops f4–11. Feet draw in f8–25, with the body carried under the filaments and a low landing f27. Branching silk reads better in motion than on the dark still. |
| Nursery Net | Front legs open a sling f2–8. The clutch gathers and pulls it low f12–24, then retracts as the legs draw back f25–33. Distinct from the upper wheel. |

## Evidence and limits

I decoded both silent 30-second 12 Hz comparison files in `setB2`. I inspected ordered image strips including every frame of compare-1 and magnified samples from compare-3, exact color crops from `B2/film/06-near.npy` through `10-near.npy`, sheet pixels, frame logs, static, return and empty stills, plus selected two-loop `B2/special` captures. The 3× material enlarges the same pixels. I compared one grayscale capture and one black source silhouette per action and inspected the source howl with breath pixels hidden. I knew the intended actions. I assessed recorded frames only. Continuous real-time viewing and live interaction remain unverified.

The five main south-facing takes used WildlifeStudy 11 at 1280×800, scale 1, tick 3610. Each contains frames 0–359 once in order. The per-animal logs identify Sand at Overworld.16.13.0, TepuiStone at Overworld.2.3.0 and rainy Grass at Overworld.6.5.0. The special takes repeat selected gestures twice. The 50 exported first and last poses match each animal's neutral sheet pose. Body placement holds in the static and return stills, and the empty stills clear the animal. The Grove static owner also has a separate moving hover cycle, so its pre-study wing fold can differ from frame zero. No sampled evidence establishes every transition phase, all neighboring actors or facings, actual feeding or danger, ordinary spacing, interruptions, save behavior, rendering cost or the outcome of proposed fixes.
