# The Grovelands at walking height

The traveler, usable objects and route across a bank should be the first things a player can find at normal zoom. A second look should tell them what grew or decayed here. This is a candidate for Steven’s review.

Implementation `29dd431be` compared with `b66234273`. Unity 6000.3.4f1, flat 16 × 24 mode, seed 65. These are crops of live 1920 × 1080 player captures. All four banks retain one level of rise. Each 16 × 48 support keeps its original coverage, collision and landing. The [source board and rebuild instructions](../../../../../ArtSource/Live16x24/Grovelands/README.md) record which studies supplied the four materials.

![The same player beside four banks before and after the redesign](Banks.png)

## How to read the terrain

| Where to stand | What to look for | What still works |
| --- | --- | --- |
| 2.0.0, east of the bank | A long root crosses the dark underside. At the cut, the side stair rises in front of the leaves. | The arch is solid. Only a real span has open ground beneath the planks. |
| 7.3.0, near (12,13) | Wet rock and hanging moss stop where the wood begins. | Two routes share (12,10). On top, the deck supports the traveler. Below, it fades for the crossing. |
| 3.8.0, near (60,10) | A shelf of gills hangs below the cap. A broad fan on the wall gives way to thinner growth near the gaps. | Walk in from the right. The front and side steps are distinct from the gills. |
| 6.2.0, between the plots | Knotted roots, exposed ribs and patches of disturbed earth. A seam, shoe or shell is already being reclaimed. | Only the strapped pocket marks a real cache. The lane and both stair approaches are open. |

## What changed during review

- When the whole side stair drew behind the foliage, a player could miss the lower flight. Putting the whole thing in front could cover the actor. Only the high pixels now repeat above the branches. Retested both orientations against the original tread pixels.
- Two giants competed with a basket or stairs. The installed supports and stair footprint now disqualify the site. Seven of the nine actual candidates in this seed remain, including the western shore at 5.0.0. Removing a basket or walking past cannot change the tree. No smaller tree shared the tested backdrop.
- A raised red growth received a second blue tint at night. Across all 47 raised plants, the night sprite now matches the phase-painted body and the occupant layer is white. The other 37 wilderness red growths were on the ground. The basket rim and stair noses keep a little warmth.
- The first compost pass repeated a pale scrap every fourth cell. Local spacing now keeps distinctive remnants apart. Darker humus takes over as the field matures. The warm pocket remains distinguishable in grayscale.
- The original bedroll looked like a stick and the note like a bone. The roll gained ties and a turned end. A folded corner and a dark ink line distinguish the letter. The basket keeps the same stock table. On fresh generation, 20 camps changed arrangement and 13 kept their original shape. All 33 retain three real objects. Existing saved props remain in their cells.

![A landing, a basket, the nighttime hazard cue and a gatherer’s camp](Landings.png)

## The clearings and the three descents

Damp arcs around springs, dark contact edges beside the fen, shed scales at fungal bends and broken grooves beside the fields occupy the floor. They never spawn another obstacle. Compare the neighboring springs at 6.3.0, 6.4.0 and 6.5.0. A shaft opens past the mature grove’s west edge. Paler columns and a lighter canopy distinguish the young fringe. Roots enclose the thicket and its perimeter catches less light.

The three mouths share an eastern descent at (52,12). Worn ribs lead toward it in the Cathedral. Paired root impressions reach across Olderdeep. At Ginmere, cracks and a powdery edge break the first pass’s smooth, water-like stripes. All three keep their original floor and lip footprint. The print is restricted to the exposed stone, with no rectangular spill onto grass.

![Matched views of the Deepest Cathedral, Olderdeep and Ginmere](Mouths.png)

## Recognition and gameplay checks

- Reviewed the full player UI, enlarged crops, reduced views and grayscale pairs. The gills beneath the shelf remain distinguishable from the adjacent steps. A single root arch can still look inviting at a glance. The closed dark underside and the lack of a plank deck are important cues. These are the implementing artist’s observations. No blind player study was run.
- Compared all 43 surface chunks at the center by day and night and from each side by day. All 172 player coordinates and visibility masks matched. The [surface inventory](Surface.csv) covers 35 wilderness formations, two inhabited places, two lairs, the woven doll and three named mouths. The wilderness contains 11 spring groves, seven fens, 11 fruiting walls and six composting fields.
- Checked 86,000 ground coordinates and their upper records, including undisclosed cells. The wilderness retained 12,205 non-grass objects and 96 stair pairs. Water, stairs, support kinds, upper occupants and blocking flags matched. The [69 changed ground records](Restaged.csv) contain only camp props and their former or new empty positions. The inventory uses `b` for bedroll, `k` for basket and `n` for note. A slash starts a new row. The table counts objects by blueprint, without comparing the contents of every inventory.
- Checked [47 upper growths](Growth.csv) against the actual rendered tile and tint after dark. The [12 location walks](Walks.csv) record 136 successful moves, checked against expected XY, tick and level on every frame. In 3.8.0 the trip climbs from the east, exits at the front and retraces the route. In 5.1.0 it climbs one flight and descends the other. The three mouths end at (51,12) facing the descent. The checks stay on the surface.
- Recorded another 28 moves each by day and night through the thicket in 6.5.0. The accepted before and after recordings match at every frame. Each contains 384 images at 24 FPS per period. The first new recording diverged at night and was discarded. Timing trials ran separately.
- The 808 targeted EditMode cases passed. Coverage includes fog and water, stationary print reuse, distinct bank faces, both side stair masks, front treads, planting, upper routes, camp inventory and inspection. The camp test also checks seeds 0 to 31 on an open fixture. The full visual survey is specific to seed 65.
- The original presentation test read the fixed camp stamp and checked the ground underneath raised items. It now reads the placed stamp, checks its entire marker set, then verifies live native floor and occupant sprites when the actual object was lifted. The four Spread failures on the original revision were three berry bushes and one sack. No Spread placement was changed.

## Timing

Three complete runs per version on Apple M5, Metal, 1920 × 1080, sync enabled. The [frame study procedure](../../README.md) uses the same 28-move route per period. Five original runs and six new runs missed move 14 at night and were excluded by the position check. Only matching runs contribute to the totals.

| Version | Walk | Average FPS | p95 ms | p99 ms | Worst ms | Above 16.67 ms |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| [Before](Before.csv) | Day | 113.39 | 9.222 | 24.897 | 50.01 | 69 / 2383 |
| [Before](Before.csv) | Night | 113.33 | 9.249 | 24.983 | 32.14 | 69 / 2382 |
| [After](After.csv) | Day | 113.29 | 9.211 | 24.925 | 50.01 | 63 / 2380 |
| [After](After.csv) | Night | 112.17 | 9.266 | 25.068 | 33.86 | 80 / 2358 |

The daytime average barely changed. Night averaged 1.16 FPS less and had 11 more frames over budget. The redesign exceeded the 60 FPS target on average. **Movement still stalls.** On the new night route, 79 of the 84 frames that advanced a step took over 16.67 ms. Day step p95 changed from 30.66 to 27.93 ms. Night step p95 changed from 25.36 to 30.29 ms.

One original night run was unusually quick across input, visibility, and painting. Median zone time on those three original night runs ranged from 7.43 to 13.66 ms, compared with 12.44 to 12.83 ms after. Other work was running on this Mac. These samples cannot establish a causal cost for the artwork. The soil is prepared once per surface change, the material reuses the terrain pass and the extra stair pixels use the existing masonry layer.

The next useful performance check is a quiet-machine replay separating the frame that advances a turn from the surrounding idle frames. The [raw timings](Samples.zip) include all six complete runs and the list of rejected attempts. After extracting, run `python3 Tools/FrameStudy/grove_report.py /path/to/Before/{1,2,3}` and repeat with `After`.
