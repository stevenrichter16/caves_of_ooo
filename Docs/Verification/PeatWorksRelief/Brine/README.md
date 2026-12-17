# Salt under sandstone

These are crops of unmodified 1440 × 900 Mac player captures. The old player was built from the walk-in-wall pass. Both players ran on the same private copies of world 2 under the Sodden, on the second floor. Original frames, action logs, the interactive comparison and test results are in the local verification folder `BrineShelf20261217`.

## On the bank

![Three adjacent brine cells before and after](Bank.png)

The salt rim follows the edges of the visible brine. The ground owns the water. The player, a light or a creature can still occupy the foreground. Only cardinal neighbors with the same live liquid can join. The brief Examine view uses the same tile. No new saved data, collision, lighting or resource rules.

![The waterline before and after filling a flask](Draw.png)

From the east bank, filling a tonic flask took four measures from the nearest cell. A darker ledge appeared at that end. Its two neighbors still held 90 each. This is a coarse cue for full, partly drawn and last 12 measures. Empty with a residual coating and completely dry have separate appearances. The salt trim identifies the liquid and says nothing about remaining harvests. Skimming crust with a dagger left all three at 90. A trip down to limestone and back kept them there.

![The traveler walking through brine with quartz to the right](Wading.png)

Walking across the pool still coated the traveler in brine. A cracked glow-quartz remained visible over the eastern cell. Continue restored the 90/90/86 split, the light and the 4/4 brine flask. When the light expired, the same lowered waterline showed through.

![A marlback gleaner at the bank](Combat.png)

The combat pair uses the second art pass just before the background adjustment. The traveler took one extra step to line up the second shot. In the final build a different encounter ended on the eastern brine cell.

## Back at the stairs

![Remembered floor behind the visible edge](Memory.png)

An explored square without a static terrain object used to turn black. Those gaps now receive the same dim background as remembered ground. This does not query hidden contents. The other two brine cells stay concealed.

## Evidence and limits

- The private desktop test exercised actual movement, examining, skimming, filling, wading, quartz, combat with a marlback gleaner, stairs, saving and Continue. Combat rolls varied. The comparison frames show matched positions.
- The game also supports distinct looks for water, mire, acid, convalessence and memory-bath liquid on valid sandstone in these caves. Those five, the very low and empty states, all 16 neighbor combinations and conflicting effects were checked with renderer tests. Only brine was encountered in play. Ice, mixtures, other substrates and authored overrides retain their existing handling.
- Unity 6000.3.4f1 built the isolated Mac player with four warnings and no errors. The final rendering suite had 1,141 passes, including all 24 cave pool cases, and no failures. Three checks were inconclusive and one skipped because the allocation counter could not detect a known allocation.
- On the Apple M5, the six full environment redraws on the identical approach averaged 4.47 ms before and 4.59 ms after. The peaks were 5.64 ms and 5.05 ms. For the entire flask route the means were 4.51 ms over 12 redraws and 4.97 ms over 15. Enemies moved differently, and the final route included extra movement. These are small samples of the environment pass, excluding other frame costs.
