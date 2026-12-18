# Scorpion tracks in Stillness

December 18, 2026. The Beating, Brine Lens. In the cool parts of dry Stillness a scorpion leaves marks where it stepped off loose sand. Look at the marks to see age and direction. Read ahead, skirt the brush or set a snare. There’s no guarantee which animal will get there first.

![Six wait turns at the cold fire ring](tracks.gif)

This is the foreground desktop game at dawn. The traveler at 53,14 waits for six turns. The scorpion follows its own route and stings for 1 HP. The 4.8 second loop joins consecutive bursts of eight frames each. During a pause the claws and loose grains can move. The prints age only in game time.

## The same walk twice

![Old and new walking views](tracks-compare.png)

Left and right use the same copy of an old seed 65 save, Overworld.17.13.0. From 47,8, set the private test clock to dark Stillness, then walk ten steps southeast to 57,18 at normal zoom. The scorpion wandered to the lower right in the second run. Nine impressions on this walk, zero in the comparison at Height. The old figure with pale claws belongs to a different walk than the bronze scorpion on the right.

![Two closer views of the same ground in different encounters](tracks-night.png)

At two zoom steps in, the second encounter above is from a saved chase. Look southwest in the separate dawn trial to get this reading.

![Fresh scorpion tracks heading northwest](tracks-read.png)

## What the prints can tell you

Only a successful adjacent walk by a live, grounded scorpion or glass scorpion can write a direction on the sand it leaves. The mark carries the place, departure time and direction. There is no link to the animal. A blocked walk, transfer or forced movement leaves nothing. The same step works for both wandering and pursuing. At Height the animal still walks and attacks. Hard ground, standing liquid and coated sand do not take prints. Only visible, explored cells disclose them. The ordinary scorpion now has a curled tail, banded shell and moving claws. Glass scorpions keep their own appearance.

![Same trail restored, weathered and clear](tracks-fade.png)

In a fresh launch, Continue restored all eight records and the same 2,498 surveyed rows. To isolate age from further animal movement, I advanced the private clock from 69,100 to 69,141 to 69,200. Each mark fades halfway through its lifetime of one hundredth of a day. Individual marks can vanish earlier in rain or if a later step overwrites them. At most 24 records per zone, including expired ones. Nothing runs on an unloaded timer. The tracker reads the zone’s existing index. Worn and fresh impressions share one cached sprite sheet. The scorpion uses its own five-frame sheet in the shared actor catalog, including the first frame in Examine.

![One tile before pouring, wet and emptied again](tracks-wash.png)

A spill originally let tracks reappear when the liquid was taken back. Water and brine both reproduced the error in tests. Coating the sand now removes the impression. In the final player I poured 12 water on 54,17, then used Fill from 55,16. The flask returned to 12/12 and Look showed plain sand. The small blue wave in the middle is the existing poured-water indicator. It still looks very abstract.

## The wrong animal

![A sari-snake interrupts a scorpion hunt](tracks-snake.png)

I supplied one knotflax cord in a separate private copy, walked east to 64,16, read the prints by the brush and set a snare at 65,16. A sari-snake took the loop and tore it. I fought the scorpion and harvested its corpse in place with just one pound free. This particular harvest produced one venom gland. The creatures were already in the world. This fight used the earlier artwork.

![Poison brew needs an empty flask, then the missing flask is supplied](tracks-flask.png)

The full water flask did not count as an empty one. I went back to the fire ring, put down my scraper to make room and advanced to the next Gathering at tick 100,400 in the test copy. The jar southeast of the fire ring gave up its [one buried flask](../ScouredCamp/README.md) by hand. Craft with the gland, select the toxic reagent and brew. I saved at 14 HP. A fresh launch of the final player restored all 2,500 surveyed rows, the poison tonic and the spent camp. No spare gland or duplicate flask. I did not throw the tonic, test a live glass scorpion or wait out a natural year.

## One body through combat

![Map, bleeding, Examine](tracks-portrait.png)

After moving the sprite into the shared catalog I launched trailVerify from the same chase. Continue again matched 2,498 surveyed rows and all eight records. I used Look north, opened Examine, then attacked north. The scorpion was down to 3 HP and bleeding. It poisoned the traveler. Examine used the neutral first pose even while the body flashed red in combat. The two isolated aging updates still wrote 32 and 24 tiles. The stationary sample had zero terrain passes in 250 frames.

![Sky-sari and scorpion converge at dawn](tracks-dive.gif)

The same six waits in trailMatch had a different ending. A sky-sari dove and missed, the scorpion struck for 3, and the traveler hit back for 4. Six passes, one full and five incremental, zero fog uploads. No creatures placed for either fight.

## Desktop rendering

Isolated, instrumented GameBootstrap players, 1440 × 900. Figures are renderer timings for short walks, taken before moving the same scorpion poses into the shared catalog. Animal decisions differed between runs, so the measured differences cannot establish a speedup.

| Ten steps | Tile writes per pass | Mean render pass | Full passes | Fog uploads |
| --- | ---: | ---: | ---: | ---: |
| Height before | 473 | 15.25 ms | 10 | 10 |
| Height after | 475 | 14.50 ms | 10 | 10 |
| Dark before | 475 | 19.31 ms | 10 | 10 |
| Dark after | 481 | 15.17 ms | 10 | 10 |

The two isolated clock advances examined 31 and 33 cells, wrote 32 and 24 tiles, and uploaded no fog. The 250-frame stationary sample with live prints had zero terrain passes or fog uploads. Returning from inventory still used a full pass with 7,517 writes and zero fog uploads. Walking still evaluates the whole visible map. The existing ComputeBuffer warning on player shutdown persists. No long memory soak.

## Reproduction

Private run directory in SoddenShale20261217. The parent comparison used trailBase and trailDusk. The spill and motion captures used trailGold. The shared sprite check used trailShared. See trailNight and trailHeight for the matched walks, trailFirst and trailGoldBack for saved tracks, trailDawn for the approach and spill, and trailPlan and trailTonic for the hunt and brew across Continue. These were disposable copies of desertPicked with the calendar controlled for comparison. The Rainfall app and personal saves were not used.

### Regression and reader checks

Three initial failures covered the missing trail. After those passed, the two cleanup failures above exposed the difference between concealing a mark and washing it away. The 1,073-case run then found four failures in the shared actor suite. The local biome override could give a different representation from the portrait or the wet body. Removed that override. The shared adapter now owns the five poses for every regular scorpion. Existing 16 × 16 custom inputs still take the single-frame path. The new art has a 16 × 24 first frame on an 80 × 24 sheet. The reader checks require exactly that frame and the first fifth of the shared sheet. A new disposal check covers all five distinct frames and the shared texture.

The two affected suites passed 33/33 on the revision, including all four failures. A complete rerun of this selection on the revised player source (trailGreen) passed 1,074/1,074 in Unity Edit Mode, with zero skipped or inconclusive. Broader game suites were outside this selection. Only the last of the three private probe applications was retained for further checks.
