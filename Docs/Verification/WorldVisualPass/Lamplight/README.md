# Lamplight · Lampwell (12,3)

The east opening of the stone ring leads down to Lampwell. On a fresh seed 65 visit, keep walking east to find a torch, lantern oil and an antidote. The nearest flight to the oil house starts at (63,10). The recovery court has a west stair at (64,16) and a south stair at (70,19).

[Watch the walk](Lamplight.mp4) · [Compare both routes in a short loop](Crossing.gif)

## The mouth at ground level

![The same entrance before and after the stone pass](Rim.png)

The earlier visit showed a dark arrow and a sequence of disconnected wall faces. The new ledge follows the actual lip, including the two isolated rocks and any gaps left by the connectivity repair. The ochre seams turn the corners. The descent has two bright jambs. These marks are part of the artwork and do not reveal hidden squares. Each frame depends on the visible owner and the four disclosed neighbors. The player, plants, dry brush, pipe and vent use their existing material and damage rules.

This comparison used the same original private seed 65 save, world-map arrival, player (40,12), day tick 39660, default play zoom and 1440 × 900 window. The first player check caught an incorrect attempt to load a Sodden street plan. A regression test now starts the renderer on the actual Lampwell surface. Another pass corrected dark backing behind the stone and dry brush. All 1,994 rows of the final ground-only comparison matched after ignoring newly assigned entity IDs.

## At the eastern approach

![Same lane before and after adding the supply courts](Court.png)

The oil house uses connected stone walls, two working doors, a brick oil bay, flagstone aisles, timber flooring and individual shade panels. A barrel holds one flask of lantern oil. The torch can be picked up. An eight-cell bridge crosses the grass lane to the south. The recovery court has rush mats, a bed, a chair and an antidote shelf.

## Access after population

| Seed | Raised cells | Ground ends of the stairs |
|---|---:|---|
| 1 | 31 | (59,9) (66,6) |
| 17 | 31 | (70,16) (77,13) |
| 64 | 31 | (60,13) (67,10) |
| 65 | 88 | (63,10) (64,16) (70,19) |
| 777 | 32 | (60,20) (67,17) |

The full crossing originally fitted only seed 65 in this sample. On a tighter approach the oil house can stand beside an open medicine porch. Both doors and both exterior stairs still work. The renderer uses the same cutaway wall, door, floor and fixture pieces in either plan. The game can leave a site flat when neither plan fits.

Automated movement climbed and descended all eleven flights. Each test blocked one foot with a snake, checked the refusal to descend through it and found a dry alternative. Tests also cover protecting the supporting turf, refusing a permanent obstacle on the approaches, operating a door, emptying the barrel and changing its sprite, removing a wall and loading back on the upper level. The game rejects any layout that cuts off an existing dry square outside the foundations. No build occupies the mouth reservation or adds a second walkable rise.

## On foot

![Torch in hand inside the oil house](OilHouse.png)

Starting two squares west of the first landing, the traveler climbed, entered by the south door, picked up the torch and equipped it. The return along the same aisle leads straight to the crossing. The image above is a twofold crop for a phone.

![Walking on the deck, then underneath](OverUnder.png)

The bridge becomes translucent around a traveler beneath the deck. A person on the upper walkway stays above the paving. The stairs west of the bed were walked both ways. The south stair returned the traveler to the field.

![Stocked shelf and the same shelf after taking the antidote](Shelf.png)

The green vial disappears when the traveler takes the antidote. The game recorded one action and the actual contents changed. The separate test for the oil barrel also changes its rendered state when it is emptied.

![The traveler on the mouth and on the first underground floor](Descent.png)

The journey ended by taking the original stair down and back. A separate combat check started beside an existing viper at (22,15). Normal movement refused to push through it. A targeted dagger throw dealt eight damage and left the dagger on the ground. No combat was staged inside the house.

The recording is an edit of foreground play at normal zoom in the isolated Mac player. Private controls selected the daylight clock and the starting positions for the approach, underpass and cave clips. Ordinary game inputs handled movement, inventory, the shelf and the descent. The video uses enlarged crops, 24 fps motion samples, cuts and held stills. It does not measure real-time performance.

## Rendering measurements

The same private save, clock, camera and two east then two west steps gave the following renderer counters. Times measure the reported paint pass. One sample per run cannot establish a stable frame-rate gain.

| Check | Previous writes per pass | Current writes per pass | Previous ms | Current ms | Current fog uploads |
|---|---:|---:|---:|---:|---:|
| Enter Lampwell | 6,800 | 7,079 | 27.74 | 183.48 | 1 |
| Four steps, average | 6,916 | 548 | 28.11 | 12.96 | 4 total |
| Return from inventory | 6,870 | 6,865 | 28.12 | 14.49 | 0 |
| Equip the torch | — | 683 | — | 11.94 | 0 |
| Take the antidote | — | 91 | — | 3.67 | 0 |

The initial paint cost more. The new room, fog and surface art all come online together. Their individual costs were not isolated. Both versions still visited 2,000 cells per step. The shelf update checked 185 cells. Idle paint and fog uploads stayed at zero over 154 earlier and 157 current frames. The twenty-three new frames fill the spare slots of the existing 512 × 10,176 texture. No recurring texture growth was observed in the code path. A long memory soak was outside this check. The known ComputeBuffer message still appears on exit.

## Continue and light

![A previously visited field above and a newly generated Lampwell below](Visits.png)

Continue restored the pre-change (40,12) save without building over the old field. All 1,994 survey rows, including entity IDs, matched exactly. A new save from (70,5) inside the oil house restored all 1,992 surveyed rows and the equipped torch. The traveler walked out of the room and down the west steps to (63,10). These comparisons cover the surveyed surface and player position. They do not compare the full save bytes.

![Climbing with the torch and reaching the east gallery at night](Night.png)

For the light check the private clock advanced to tick 45330. The traveler returned by the west stair and crossed the interior to the gallery through the east door. The earlier daytime recording caught two faults after time passed. Petal residue showed as grey punctuation and the grass around hot vents darkened into rectangles. The ground now keeps thermal and loose-residue overlays separate from the underlying grass. Only a visible, unmixed petal state receives the small pink litter sprite. The first surface frame after coming back from below had been waiting for the fog pass. Checking the current visible cell and site before that pass fixed the delay. The movie's closing cave sequence is the repeat after this correction, from the restored upper visit.

![Dagger targeting and the ground after the hit](Fight.png)

The ground combat check used the same controlled daylight visit as the walk. The viper was neutral, and the attack changed reputation in the private test world. No personal save was used.

## Regression scope

All 479 distinct Unity EditMode cases in the final run passed. Coverage included both Lampwell depths and the mouth, sinkhole stacks, upper movement and door invalidation, the earlier Spread work sites, cave exits and the Spread environment catalog. The five world seeds above were tested after generation. Only seed 65 was walked in the foreground. Other world seeds, adversarial simultaneous edits and a full overnight run remain unverified. The next review starts at (8,4).
