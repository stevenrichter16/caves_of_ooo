# W09 · A bite that falls short

[Native comparison](Native.png) · [Captures and projected poses](Comparison.png) · [Source masks](Outlines.png) · [Eight directions](Directions.png) · [Boot and readout gaps](Gaps.png) · [Two proposed drawings](Tip.py)

**Source study only.** The bat should turn toward the traveler with open jaws and leave a visible gap. In BR7 the folded wing and two hanging tips make the miss resemble a spider pulling back. The stripe over the traveler is easier to see than the bite.

## Change to test

The [proposed patch](Tip.py) replaces only `_BANK_SHORT` and `_BANK_EMPTY` in `nocturne.py`. Keep the existing hit, withdrawal, rest, palette and timing. In the 32 × 32 opening drawing the eye moves from (12,12) to (11,10) and the tooth from (11,15) to (10,13). The far wrist rises from (18,6) to (23,4). A larger opening below the tooth separates the two jaws. The tapered near wing replaces the paired hanging tips. Trial B kept a long chin and still split into two feet.

In the [native rows](Native.png), each location shows the BR7 projection followed by the proposed source. Median colors sampled from BR7 approximate the two scenes. The open jaw and continuous sloping wing separate most clearly in the cavern. On the summit the stripe still competes with the muzzle. The shared vertical miss keeps a side view, so upward and downward aim remain uncertain.

## Clearance

- **Actual BR7.** Cavern film frame 110 is 09UM sample 18. The stripe spans x=224–239 and y=410–413. At y=411, pixel 240 is floor `#100a05` and 241 is outline `#7e8768`. This leaves one pixel of ground.
- **Projected study.** The [readout check](Readout.csv) retains x=240. The nearest outline is x=243 on that row at onset and x=242 at closure. At least two pixels remain across all four rows in both edited poses. The existing withdrawal narrows this to one. The stripe disappears at 09UM sample 25 and 09MW sample 26.
- **Both travelers.** The [mask check](Clearance.csv) covers eight directions, two traveler bodies, both reflections and five miss poses. [An earlier wrist](Bank.py) at (22,4) put the outline diagonally against a boot to the north. Shifting the top two rows one pixel to the right cleared the corner. All 160 cases now retain at least one floor pixel beyond the outline, including the diagonal check. The revised drawings clear 1,344 neighboring wildlife placements including the outline. The unchanged final settle still places its rim on 72 of 672 neighboring masks. No opaque pixels overlap. Resident counts repeat across traveler choices in the table and are counted once here.

Retest in world 65 at tick 3610 using combat seed 14. Place the traveler at (14,15) in `Overworld.2.7.2` and (19,8) in `Overworld.2.3.0`. Compare the first two poses with the bar present, then verify the shared return at speed. The new drawings have no player footage in this study.
