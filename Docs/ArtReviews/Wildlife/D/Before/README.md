# Batch D · Original field encounters

[Play the three encounters](Field.mp4) · [Submitted frames](FieldKeyframes.png) · [Staged contact](Melee.mp4) · [Staged misses](Miss.mp4) · [Residents](Residents.png) · [Enlargement](Residents-2x.png)

The control is `59c83db89`. These are silent 1280 × 800 Unity player recordings at normal zoom. Every submitted frame retains its own unscaled display time, rounded to 1/60000 s. Loading between shots is omitted. Capture includes readback and provides no rendering speed estimate.

## Actual turns

The traveler starts at the recorded location and tick, then spends normal turns. A Sky-Sari present after Urqu arrival at (36,4) shadows (39,11). Waiting four times gives the eagle three actions and the traveler loses 38 HP once. In the second take the traveler instead moves to (38,11) before impact. The eagle dives at the old mark. No strike, roll or damage occurs. At the flooded bank a resident Maw-Toad at (28,2) bites the waiting traveler after two inputs for four damage. Compare the [turn ledger](FieldTurns.csv), [action log](FieldEvents.csv), [submitted transforms](FieldTimeline.csv), [result table](FieldEncounters.csv) and [source traces](FieldTrace.zip).

The original eagle is still 178 screen pixels from the mark when the player first flinches. Hurt ends around 141 ms. Its center enters the tile at 241 ms. A cell crossing is an estimate. Judge talon contact separately. The toad keeps its old pose through the bite. The [frame audit](FieldChecks.txt) verifies all 490 timestamps. Earlier probes looking for the eagle before arrival or introducing a second attacker were excluded. A resident and an arrival can both occupy the same area. Validate who inflicted damage.

## Staged attacks

The other three residents each took an action without initiating an attack in two paid waits. For comparable close-range playback, the probe places each actor and calls ordinary melee with a fixed roll. These clips test the renderer and resolver. They do not claim that passive animals hunt the player. All five creatures keep their original art through the event. Even the red mouth remains stationary.

[Ten hits](Melee.csv) · [Five misses](Miss.csv) · [48 action checks](Directions.csv) · [Original logs and placements](Actions.zip) · [Full frame index](MeleeFrames.csv) · [Miss index](MissFrames.csv) · [18-shot detail](Contact-3x.png) · [Sheet frame map](Contact.csv)

Each silhouette was checked from the eight adjacent cells plus a westward miss. Three additional shots cover the common-ink toad on stone. At roll seed 2 the bite can roll twice for a single attack. At seed 14 the same actor rolls once and misses. Validate action identity, hands, HP and actor separately.

## Recognition at 1×

[Existing inhabitants in order](Residents.png) · [Exact coordinates and textures](Residents.txt)

1. The pale eagle has a legible span, but the symmetric wing outline can pass for a moth and the hook vanishes.
2. The lizard has an appealing raised nose. The tall dark tail can look like a second head and the yellow eye falls into the terrain.
3. The dark Singer’s two small eyes and dorsal marking run together under summit cloud. Try lifting the throat clear of the legs.
4. Retain the Peat Works toad’s broad dark cavity and warm lip against water. Its frontal mass and repeated teeth need a stronger hinge at contact.
5. The Glasspane Frog shows its back. Separate the long supporting hand and the heart from the dark pond edge.
