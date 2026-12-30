# BR9 · Who lunges and what lands

[Gameplay at 1×](RetestNative.png) · [Bat at 5×](RetestMiss.png) · [Boots at 12×](RetestBoots.png) · [Bill at 5×](RetestPeck.png)

The player should see the bat bite short and the Steward reach the traveler with its bill. At 1× the paired rows show summit, cavern, eastward peck and westward peck. BR9 is second in each pair. The bat comparison starts at BR8. The bill comparison starts at BR7, before the cheek changed.

## W09 · Cave Bat

**The bat leads the attack in BR9.** The raised wing sweeps back from the face while the traveler stays upright. BR8’s hanging points resemble legs, and the chest stripe can look like a counterattack. The folded withdrawal still looks briefly spiderlike after 108 ms.

The [open jaw at 14×](RetestJaw.png) shows how much the pose matters. The outline leaves only one visible pixel of ground inside the mouth at onset. The first captured closed jaw appears at 75.3 ms on the summit and 74.1 ms underground. Cavern pixel (240,411) stays clear in both poses.

**I can see the short dash at 1×.** It looks like a foot underline, strongest in the [cavern](RetestCavern.png). On the [dusty summit](RetestSummit.png) I would rely on the gap and the still traveler to read the miss. The dash alone could be a selection mark.

| Capture | BR9 dash in screen pixels | Last visible | First absent | HP throughout |
| --- | --- | --- | --- | --- |
| 09MW | x308–315, y254–255 | 24 at 141.9 ms | 25 at 157.9 ms | 40 |
| 09UM | x228–235, y422–423 | 26 at 141.7 ms | 27 at 157.6 ms | 36 |

Both dashes begin at sample 18. BR9 replaces the 16 × 4 stripe with eight pixels across the lowest boot row and eight on the floor. The upper row covers seven boot pixels on the summit and five in the cavern. At onset the dash has luma 148. The median immediately below is 113 on the summit and 11 underground.

## W07 · Sima Steward

**The pale edge survives in both directions.** Eastward the pack still hides the bill tip. The cheek carries a short hook into the pack, clearest when the traveler changes drawing. Westward the whole diagonal stays visible. All four pecks reduce HP from 33 to 28.

| Capture | First peck | First clamp | Last clamp |
| --- | --- | --- | --- |
| BR7 east | 2/9 | 3/9 | Same sample |
| BR9 east | 5/12 | 5/12 | 7/12 |
| BR7 west | 9/9 | 9/9 | 9/9 |
| BR9 west | 12/12 | 12/12 | 12/12 |

BR9 east holds five pixels through samples 18–22. At sample 23, 100 ms after onset, traveler drawing 4 gives way to drawing 0. Two more pale pixels emerge. BR9 west exposes all twelve in every sample from 18 through 23.

## Evidence

[Sample times](RetestSamples.csv) · [Bill pixels](RetestBill.csv) · [Revisions and RGB checksums](RetestCaptures.csv)

Informed review of captured frames at 1280 × 800, world 65, tick 3610. Combat seeds were 14 for misses and 2 for hits. All 736 native crops match the raw frames byte for byte. The detail plates use nearest-neighbor enlargement. Luma uses Rec. 709 weights on recorded RGB. Bill counts use the two pale colors in source columns 0–9, mapped through reflection and counted when screen R > 180 and G > 165. Dust differs between takes. Recognition at speed by an unfamiliar viewer and other approach angles remain untested.
