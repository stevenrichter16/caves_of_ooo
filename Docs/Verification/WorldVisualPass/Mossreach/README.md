# Mossreach · stairs and the speaking bank

[Play the staircase comparison and the visit to the Choir](Mossreach.mp4)

## Standing on the steps

A single bright column had made the rise look like a ladder. Four solid steps now widen toward the foot of the bank. Each one has a darker front, a narrow lit edge and a broader worn surface. The material follows the bank. The timber has end cuts and small pegs. Cut stone has staggered joints. The flared foot uses one shared wide sprite on the existing sheet, behind any person standing beside it. The upper pair belongs to the bank tile, so seeing the foot alone does not reveal the upper landing.

The old ground anchors were five pixels up the near face and nine up a side flight. They now sit eleven and eighteen pixels up, respectively. The upper landing stays at twenty-six pixels. The weight shifts follow the same contact points in reverse on the descent. On a front flight the traveler shows the pack climbing and faces the viewer going down. The new poses share a single extra row on the traveler sheet. Other animated actors keep their existing walk cycles. Creatures without motion frames still move directly between tiles. Their bodies, eyelids and outlines use the new height.

The first timber draft is above the finished flight. Both pictures are from the new bank in the same light.

![Timber steps before and after widening](steps.png)

The same stone staircase at Brine Lens, first in Strandline and then in Mossreach.

![The old stone ladder and the new stair](stone.png)

Read each row from left to right. The traveler climbs the east flight in the first row and descends the west one in the second. The approach takes 0.17 seconds and the change of level takes 0.24 seconds. Turn costs stay the same.

![Four frames on the way up and four on the way down](climb.png)

Both side flights are in the Beating. At (16,14) the traveler walked right from (21,15), climbed through (23,15), turned around and came down to the left. At (4,15) the old summit save opened at (33,6). The traveler descended to the right via (36,4) and finished at (38,4).

![Left descent at the western edge and right descent at the eastern edge](sides.png)

## The upper bank

The isolated player loaded a seed 65 save at (1,1). Controlled arrivals and a staged clock put the first visit to (7,3) at tick 39660. The matching starts have 1,518 identical survey records. No new resident, fruit or loot was created for the rise.

The water still occupies the same three basins. At the west fork, the speaker at (21,8) reaches up through the moss at (21,9). Two planks at (15,10) and (16,10) span water that remains underneath. Timber stairs at (22,11) and (14,12) join dry land. The east speaker stays in the shallows at (61,8). The open road still works for a traveler who wants to keep walking.

![Former flat bank above, raised crossing below](bank.png)

Starting from the saved arrival, the traveler drank a healing tonic and started the walk at (22,14). Four northward moves brought the traveler to the top. One westward step put the speaker within earshot. Asking about the Rot Choir yielded the story of its origin.

![The speaking tendril answers](answer.png)

From (20,10) the player harvested two grove-red at (19,10) and saved. Continue kept the fruit in the pack and the empty space on the bank. The remaining growth at (18,10) was still visible. Six steps west crossed the two planks. Three south returned to the road at (14,13) with 40 HP. On the earlier attempt a mosshulk landed a fatal 26 damage at that end of the crossing. The raised route does not guarantee safety.

![Game view on returning to the harvested bank, shown at native resolution](return.png)

Separate starts on that same visit checked the low ground. The traveler walked from (42,16) over the vent at (42,18) and out to the right. Both vents were present. No burst or damage was observed on this pass. From (37,8) the traveler struck a sari-snake for six with the dagger and earned Melee practice. The snake had eight HP left.

The old flat visit and the new raised visit each matched their own save across all 1,949 visible records on Continue. The upper-floor harvest matched all 1,770 records on a second Continue.

## Other shorelines

The second set of arrivals started from the same private save at ticks 39700 through 39900, spaced forty ticks apart. All visible records agreed before and after at (0,0), (5,0), (0,1), (5,1) and (1,5). At (0,8) a single tongue holds a voice and red growth, with two approaches and no span.

![Single tongue before and after](tongue.png)

The same place at a staged late hour, tick 45670.

![Two staircases in shadow at the edge of the pool](dusk.png)

## Desktop rendering

| Matched action at (7,3) | Strandline | Mossreach |
| --- | ---: | ---: |
| Arrival tile writes | 6,158 | 6,189 |
| Arrival paint time | 20.28 ms | 17.53 ms |
| Mean writes on three steps east | 375 | 372 |
| Mean paint time per step | 11.70 ms | 10.21 ms |
| Changed fog cells across the three steps | 331 | 331 |
| Fog uploads across the three steps | 3 | 3 |

These are single runs. The other rise at (0,8) took 6,295 writes and 17.40 ms on arrival, up from 6,275 and 14.48 ms. Every walking step still checked 2,000 cells. The climb averaged 436 writes and the nine moves back to the road averaged 327. Harvesting wrote 248 with no fog upload. The dagger strike checked 44 and wrote 21, also without a fog upload. Returning from dialogue produced no terrain pass. Across the 368 idle frames in the matched Mossreach run and 750 in the six other arrivals, there were no map paints or fog uploads. The existing ComputeBuffer disposal warning at shutdown remains.

## Sampling and controls

The two design studies suggested separated banks and a long mossy tongue above a fork. In the finished world, the original contour determines which survives. Five fixed world seeds (1, 17, 64, 65 and 777) produced 35 populated wilderness Fens. Six fit the first attempt. None of those carried a crossing. Allowing the receiving bank to turn immediately toward the open ground produced 12 usable rises. Eleven are on one bank. One spans a fork. The other 23 stayed flat. Five of the raised sites have a cave stair. The protected Woven Doll site has no rise.

An independent flood using the actual movement rules checks every accessible cell on top, both directions of each transition, all dry exits and the route to each cave stair. It runs again after removing the resident. A snake blocking either stair leaves the other available. A permanent wall cannot block the stair, and the occupied bank survives a save and reload. The original basin tests still require three pools and at least one rooted speaker in water.

The final run passed 138 of 138 EditMode checks. A wider intermediate run had 414 passes, nine failures and one skipped allocation measurement in 424 checks. The nine failures involve acid art and hazard overlays in FlatPixelCausewayUpperTests. A separate clean build of 609a830ff reproduced the same nine test names and failure messages among 38 checks. That issue remains open.

These are foreground captures of the isolated desktop player at 1440 × 900. Some views are enlarged for reading on a phone. The private driver staged the clock, world-map arrivals and selected starting positions. It queued normal movement, interaction and save inputs into Unity. No test driver is in the release. The two horizontal recordings capture just that player's window from outside Unity, so the start of each keypress is visible. The other clips use the game's own frame capture. Ambient motion continues between turns.
