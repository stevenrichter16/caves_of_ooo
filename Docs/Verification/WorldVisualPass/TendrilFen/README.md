# Grovelands • water, speakers and fruiting walls

Seed 65. The pictures below come from foreground Mac standalone runs at 1440 × 900 in an isolated copy. In paired images the older view is on top or on the left. Both runs use the same position, camera scale and game clock. Clock changes, chunk arrivals and walk starting positions were controlled. Keys drove actual movement, conversation, attacks, harvesting and saving. Rain particles, wandering actors and damage rolls can differ. The approved player build on the desktop is unchanged.

## The ford at (7,3)

![The same two channels in dry weather before and after](stream.png)

![Rain and the water line before and after](bank.png)

The [Tendril Fen builder](../../../../Assets/Scripts/Gameplay/World/Generation/Builders/GrovelandsFormationBuilder.cs) already lays down two channels. The shallow rim now follows the disclosed bank, leaving the crossing itself exactly where it was. No high northern wall. The stationary speakers have a throat lit through the gills, a curled stem and tiny wakes on the water. On land roots take the place of the wake.

![At the water's edge, facing the tendril at 61,8](throat.png)

![A four-second loop of the new tendril](choir.gif)

![The same fan in the conversation header](voice.png)

![A dry root in the grove at 6,5](inland.png)

## The rows at (7,4)

![Before and after at walking scale](line.png)

![Close view of the same shelves](whole.png)

A detached fruiting body is a short violet fan. Neighbors share one central cord with shelves of different heights. The [object description](../../../../Assets/Resources/Content/Blueprints/Objects.json) calls for violet over ochre. The old rows looked like individual drops you could walk between. Connections now depend on visible living neighbors. A cut breaks the cord and the two ends redraw. This has no effect on collision.

At (13,6) the intact shelf had 8 HP. After two hits it had 4 HP and showed a pale split immediately. After breaking through, only grass remained at the struck cell.

![Intact shelf, cracked core, then passage](break.png)

![The hedge before and after a player cut. The opening reveals the real growth behind it](gap.png)

![Same dagger attack on a sari-snake, including its nearby outline](hit.png)

## Vein and vents

![A cut of Choir iron before and after extraction at 1,5](extract.png)

![Vents at 7,5 before and after](plume.png)

The ore broke out in plates, the vein disappeared and the underlying grass returned. The game reported the loss of 15 standing with the Rot Choir. This follows the existing law against digging at the grove, also described in the [grove sign](../../../../Lore/Codex/11_ChoirGroveSign.md). The mineral lips are drawn separately from actual emitted gas. A vent sprite alone says nothing about the present concentration.

## Verification

- Compared with b8ab4a098. The first five focused tests failed before the changes. A later actor check still expected the previous portrait texture. It now checks that the new world animation and authorized portrait share the same art. All 747 targeted tests passed at this stage.
- The first real wall strike exposed a stale image. The frame test had explicitly requested a redraw, masking the missing damage notification. Solid vegetation lacks the masonry tag. It now requests a local refresh as it crosses half health, and the revised test delivers structural hits and counts the notifications. The second run passed all 383 selected checks including damage, silhouette, visibility, destruction, adjacent walls and both palette endpoints. Test runs overlap.
- Continued from a private F5 at (31,14) in (6,3) at tick 30070. Also continued from a pre-change F5 at (20,4) in (7,3) at tick 30100. All 1,520 rows at that second start matched after sorting, including entity IDs. The visual pass added no persistence fields. No check used a personal save.
- The ford runs used controlled rain and dry daytime light, and the wall runs used the rainy dark period. Offscreen actors, exact HP after random hits, and weather particle positions are not lockstep comparisons.

## Rendering cost

A five-circuit sample at (29,10) in (7,3) compared the old app and the new art before the last split notification. Each run walked, waited and reopened the view after inventory. Both made 40 zone paints, 35 full and 5 local, with 30 fog uploads. Mean paint was 4.80 ms before and 4.39 ms after. The largest paint rose from 7.47 to 7.78 ms. Median walking writes stayed at 277, median UI return at 6,508. The last shambler position differed. This small sample cannot establish a general speedup.

During the final four-second voice loop the game drew 508 frames with zero zone paints and zero fog uploads. The wait refreshed 29 cells for two writes. A single first strike refreshed 18 cells for 22 writes. Neither needed a fog upload. Returning from inventory still checked 2,000 cells and issued 6,524 writes. This remains a weak case.

The existing tile catalog carries the four known bank directions into the new sprites. A search for tree crowns or another shelf skips unrelated lone occupants. Piles still resolve their top visible occupant. The added graphics share the existing two light palettes and reusable intermediate sheet. They increase the fixed atlas size. No long-session leak test was run. Both players still report a ComputeBuffer disposal warning at shutdown.

Isolated evidence inside the SoddenShale20261217 run directory includes strandOld, strandWalkOld, strandKeep, strandTrip, strandCut, strandBenchA/B, strandGate and strandGate2. Most of the region, other seeds, protected sites and the cave entrances still need their own coverage.
