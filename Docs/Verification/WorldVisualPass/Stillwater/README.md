# Stillwater · seven Tendril Fens

[Play the visit](Stillwater.mp4) · [Address inventory](../Wayside/AddressReview.md#grovelands) · [Original speaking bank](../Mossreach/README.md)

## What changed

A lone tendril keeps its home in the shallows. In that case the first bank grows around a stand of grove-red. When the Choir has several voices, one can speak from the moss while another stays in water. A bank needs a real plant or a reachable conversation. The placement uses the residents and plants that the fen already rolled.

The old bank looked for two water voices, an empty center and room for a short, mostly straight strip. That left five of seven fens flat on seed 65. The new layout starts at a dry entrance and follows the actual waterline. It can give some turf back to the lower path to keep a pocket open. Where the channels and dry land allow, it can reach a second root across open water. A distant stand can have a separate rise with two stairs of its own. The middle of the road, cave descents and dry ways to the low voices still have to work with both banks in place.

## The seven comparisons

The upper picture in each pair is Wayside at `28c69a1ed`. The lower one is Stillwater. Both runs started with the same private seed 65 save at (55,10) in (1,1), tick 19200. The clock and world arrivals were staged in the isolated foreground player. Each view uses the 1440 × 900 desktop window at normal zoom with the sidebar removed from the capture. The camera follows (40,12). Normal light, local weather and fog remain on. These views cover the disclosed area around the arrival. They leave the outermost columns and any hidden ground unexamined visually.

All seven already showed the [three-basin design](../FenBasins/README.md), broken fungus shelves and the updated Grovelands surface at the start of the pass. The build uses the existing moss, timber, water and grass sprites. This pass changes where the terrain and residents go.

| Address | Tick | Top cells | Separate banks | Planks | Speaker above | Raised plants | Ground feet of the stairs |
|---|---:|---:|---:|---:|---:|---:|---|
| [(0,0)](north.png) | 39720 | 20 | 1 | 0 | 1 | 2 | (58,15) (60,15) |
| [(5,0)](head.png) | 39780 | 11 | 1 | 0 | 1 | 2 | (58,13) (62,13) |
| [(0,1)](west.png) | 39840 | 36 | 2 | 0 | 1 | 4 | (14,11) (20,12) (55,12) (61,12) |
| [(5,1)](pond.png) | 39900 | 41 | 2 | 0 | 1 | 3 | (17,13) (21,11) (57,12) (59,12) |
| [(7,3)](fork.png) | 39660 | 40 | 2 | 4 | 1 | 4 | (14,12) (21,12) (57,11) (66,12) |
| [(1,5)](deep.png) | 39960 | 40 | 2 | 0 | 0 | 3 | (21,10) (31,12) (54,13) (58,14) |
| [(0,8)](tail.png) | 40020 | 45 | 1 | 0 | 1 | 3 | (51,13) (67,17) |

The geometry counts are from independent, fully populated generator visits. The screenshots use seven successive visits in one play session. Keep these observations separate when comparing another world.

![Two banks in the fork fen](fork.png)

![The solitary water voice and two harvest routes](deep.png)

## Generation and access

All 216 selected EditMode cases passed in the isolated project. After the last shoreline and stair adjustment, all 103 cases in the narrower repeat passed. Neither run had skips. They cover the Grovelands generator and its adversarial checks, formation, bestiary, grove law, upper layout and tiles, Tendril Fen, Springwell, Sporewalk, Loamyard and Salt Shelf.

The five seeds were 1, 17, 64, 65 and 777. Before the change 12 of 35 ordinary fens generated banks. After the change all 35 did. There were 55 banks with 1,155 upper cells, including 63 planks over water. 20 locations had two separate banks. 14 locations had spans. 26 had a raised speaker. 108 existing plants grew on the upper floor. All 17 cave descents remained reachable on dry ground. The Woven Doll remained protected.

The checks require cardinal steps out and back using the game's step rule. Every component needs two accessible stair pairs, an approach beyond each foot, a clear landing, a way to use the floor and an independent route back. The checks repeat after removing the upper speaker where present. Each of the seven seed 65 addresses also gets a player climbing every flight. A snake then occupies the foot. Direct descent must fail, the alternate route must reach the western road, and normal descent must work when the snake moves away. Wall placement on protected routes is refused. Three save round trips remove a plant and check the remaining tendrils, player level, stairs and foundations. These checks cover the sampled worlds. An unsafe fit in another world can still be declined.

## Foreground walks

The private player generated 12 banks and 254 upper cells in succession. Its last fen had two banks where the independent test had one. These measurements use the actual saved stair pairs, the on-screen walks and the ending coordinates. Each test started on the ground. The clock and initial visits were controlled. The traveler was placed at a clear approach or foot between tests. Walks, conversations, combat and harvests used ordinary game commands.

| Map | First flight to other foot | Second bank |
|---|---|---|
| (0,0) | (60,15) to (58,15) | |
| (5,0) | (62,13) to (58,13) | |
| (0,1) | (20,12) to (14,11) | (61,12) to (55,12) |
| (5,1) | (21,11) to (17,13) | (59,12) to (57,12) |
| (1,5) | (21,10) to (31,12) | (58,14) to (54,13) |
| (0,8) | (30,10) to (36,10) | (50,13) to (63,11) and back |
| (7,3) | (12,11) to (21,12) | (57,11) to (66,12) with Continue |

The first row shows the two north-edge visits. The next four show both banks of (0,1), (5,1), (1,5) and (0,8). The tighter crops keep the original pixel size.

![On foot at ten banks](visits.png)

At (0,8), rain set in during the eastward walk. An early version put the two side stairs almost on top of each other. The final bank opens on opposite sides. Narrow empty spurs can recede when that gives a usable cell back to the low ground. The first trim invalidated a seed 17 landing, so both landings are now selected before any cuts.

### Voices at the fork

At (7,3) a mosshulk killed the traveler on the first west crossing. After reloading, the traveler took the eastern flight to speak to the Choir at (61,9), then picked two grove-red from (59,10). The private save at tick 40100 opened on the bank at (60,10). The stand stayed picked and the other fruit remained on its own tile. The traveler crossed the planks and descended to (66,12).

![The Choir speaks on the raised moss](voice.png)

![The plant to the left of the traveler before and after harvest](fruit.png)

A second attempt on the west bank started at the other stair and cleared the crossing. From (21,12) the traveler walked east around the foot and back along the low shore to (21,9). Chat with the tendril at (21,8) worked from dry ground. The video joins those successful walks, with a cut between staged starts. The rain arrived as the traveler spent turns.

## Persistence and rendering cost

After closing and relaunching the isolated app, the old (0,8) visit matched 1,985 visible survey rows and an old flat (0,0) visit matched 2,018. The new (0,8) visit matched 1,985 and the picked bank matched 1,644. These comparisons cover visible entity and tile records. The save tests check the actual floor and support data.

| Matched observation | Wayside | Stillwater |
|---|---:|---:|
| Seven arrivals, median redraw time | 13.49 ms | 13.60 ms |
| Median arrival writes | 6,295 | 6,362 |
| Idle frames, no redraws or uploads | 970 | 972 |
| Four steps east and back, average redraw | 11.15 ms | 11.58 ms |
| Writes per step | 376 | 373 |
| Pack return, one redraw | 11.78 ms | 13.19 ms |
| Pack return writes | 6,326 | 6,306 |

Both four-step runs began at (40,12) in (0,8) on tick 40020. Each step still checked 2,000 cells. Both runs had 280 fog cells and four uploads. Each arrival uploaded once, each pack return zero times. The harvest took one 8.65 ms redraw, 270 writes, no fog upload. These short samples measure drawing, with noise from other desktop work. The added surfaces cost some arrival writes. Generation time and long-term memory usage remain unmeasured. The existing ComputeBuffer warning at quit remains open. No rendering cache, save format or input driver changed in this pass.
