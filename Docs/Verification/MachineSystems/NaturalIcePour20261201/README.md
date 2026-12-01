# The same pour gives different footing

The question was whether a traveler could choose where to spend one
measure of water and anticipate a consequence. The ordinary dry route,
a wet limestone square, and a slick patch on visible cold terrain each
use existing rules. The selected pour gives the conditional ice cue
where a visible cold source and the loaded water-to-ice reaction support
it. The preview leaves the vessel, ground and clock alone.

## Matched starting save

Seed 65, cave `Overworld.12.3.3`, traveler at `(47,20)`, tick `10080`.
The save came from ordinary play and held a worn cold-proofed cloak,
one water in a flask and two measures of proofing in another. The dry
approach took 22 steps. A bear hit reduced HP from 27 to 12 on the way.
The branches used copies of the same earned checkpoint. No items or
terrain were supplied.

| Existing Mac `bc73aa607` | Result |
| --- | --- |
| Walk west onto dry sheet ice at `(46,20)` | One step with no visible slip or new cold effect while wearing the earned cloak. |
| Pour one water west onto the same sheet | The picker showed only the amount and vessel result. Look showed the physical water puddle and three turns of slippery ice at tick `10090`. |
| Pour one water south onto dry limestone `(47,21)` | The picker showed the same amount and vessel result. Look showed a water puddle and an ordinary water coating. |

The comparison supports a targeted preview. A second terrain rule or a
new preparation requirement would have changed an already useful dry
crossing. The ice trial measures the observed coating and its timer.
Slip probability and how often a wanderer uses the trick remain open.

## Standalone Mac replay

The signed candidate `a53f78bf9` showed the ordinary water preview on
limestone. Canceling kept the flask at `1/12`. On the sheet the same
selected flask added “Spilled water may form slippery ice.” One pour
spent the measure and advanced the game from `10080` to `10090`.
Readback found flask `9873` empty, flask `10242` still holding two
proofing measures, and the one-measure water puddle `72085` on the
same tile as the original sheet `72045`.
A manual save and a fresh launch through Continue kept the water puddle
and all three remaining ice turns. Look showed the same location and
12 HP. In an earlier candidate attempt, the bear killed the traveler
after the pour. That branch supplied preview evidence only.

The universal Mac build took 21.1 seconds on Apple M5 with zero errors
and four warnings. The private runs checked the starting archives,
866 normal save files, both preference files, and retained apps.
Independent gameplay review confirmed the exact replay and preservation.

[Limestone preview](01-bare-preview.png) · [Water on limestone](02-bare-water.png) ·
[Ice preview](03-ice-preview.png) · [Ice after Continue](04-ice-after-continue.png)

## Native verification

The initial run reproduced two missing-preview cases and passed six
controls. The final 276 focused checks passed in 21.2 seconds on Apple
M5. They include local and radiating cold, unseen and diagonal sources,
dry ground, a prepared bed, oil, competing heat, and missing reaction
data, as well as existing liquid and reaction rules. Independent source
review led to checking the loaded reaction and slippery coating before
offering the hint. The full-game regression remains open.
