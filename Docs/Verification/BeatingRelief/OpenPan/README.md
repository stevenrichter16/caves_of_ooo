# Open ground in the Beating

In a private Mac player at 1440 × 900, the same approach in the same world now has wind-streaked sand, bare salt and sandstone. The crops omit the landmark. Travel to the area and the starting positions were controlled.

![Same open stretch at normal zoom](QuietReach.png)

![The edge of visibility by exposed salt and stone, enlarged](QuietStone.png)

The original site had fallen outside both the wilderness art and settlement art. It now uses the outer flats’ materials. Generation, traversal, inventory, interaction and encounter rules are unchanged. The old terrain memory format also covers this site. Only a visible light can spill onto nearby visible ground after dark. The light and ash share existing texture space with the outer flats.

## Play and cost, December 18

The two art builds repeated an attack, four steps west, a pack visit, a save and a fresh Continue. In the final run a brittle hound dodged both swings, missed in return and took four damage from Rejoinder. Combat rolls differed between runs. Continue restored all 1,890 surveyed entries at tick 2,780. A controlled wall removal then changed nine fog cells in one upload. At night the lit ground remained local and the actor readable at close zoom.

| Four walking passes in each run | Mean environment writes per pass | Mean sampled rendering time | Fog cells changed across the four steps |
|---|---:|---:|---:|
| Original text view | 13,680 | 11.80 ms | 0 (text view) |
| First art pass | 7,874 | 26.55 ms | 479 |
| Reusing unchanged ground | 2,573 | 25.39 ms | 479 |

Walking still rechecks all 2,000 cells. The optimization reduces writes by about 67% against the first art pass. It leaves full visibility checks in place. Timings are short samples of this renderer on one Mac. The difference in writes is much clearer than the change in time. The richer scene still costs more than the text version. Combat refreshed 49 cells with 41 writes and no fog upload. Closing the pack caused a full refresh without a fog upload. No terrain writes or fog uploads occurred in 121 idle frames, 97 after Continue or 144 at night. The existing ComputeBuffer warning still appears on player exit.

Private evidence in SoddenShale20261217 includes unseenOld, panLive1, panLive2 and their reload checks. The verification player is isolated from the release and personal save.

The broad check ran 1,105 cases. 1,101 passed and three allocation probes were inconclusive because the positive control failed to register. The failing roofless ruin check still used an old midday tick, now dawn. Rebased that and related shade fixtures on the day length. All 143 targeted reruns passed. The timing correction changes tests only.
