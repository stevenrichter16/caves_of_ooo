# What stopped the step?

In the Grovelands I could see rock and green growth along the edge of a sinkhole. Could I step onto it? The useful answer was whether that particular step was blocked. Pointing out a way down would have given away a different discovery.

## Before and after

I walked from (55,22) to (50,16) in Overworld.4.6.0. C and Examine to the north described spray and plants on the rock. Two north inputs produced no feedback. In Ginmere, C and Examine to the west already explained that a stalagmite blocks movement. Walking into it was just as quiet. Changing Examine alone would still leave the traveler guessing whether the step registered.

In the final private build I used the same two starting positions. Each pair of blocked inputs left one line in the world log. The successful alternatives cost one turn each.

| Place | Two attempts | Position and tick held | Next step |
| --- | --- | --- | --- |
| Grovelands, north | You can't walk through the sinkhole lip. | (50,16) at 25967, 10 HP | East to (51,16) at 25977 |
| Ginmere, west | You can't walk through the stalagmite. | (44,17) at 2760, 40 HP | North to (44,16) at 2770 |

I saved at the blocked rim and used Continue in a fresh player. The same north step left the traveler at (50,16) on tick 25967. East reached (51,16) at 25977. The reader text itself did not change.

![Examining the Grovelands rim describes the spray on the rock.](1-rim-examine.png)
![Two blocked steps at the rim left one message at tick 25967.](2-stopped.png)
![West was blocked by a stalagmite at tick 2760. North was clear.](3-stopped.png)

## What was checked

* Use the actual object reported by movement only when the square and occupant are disclosed. Keep prior handling of creatures, doors, locks, special barriers, paid interactions and more specific messages. A hidden object cannot borrow another object's name. Identical consecutive feedback is suppressed. Showing the wrong object or obscuring a useful action message would invalidate this approach.
* Native Unity EditMode began with 28 passes and three failures from the missing message. Final results were 514 of 514, including a pass across 84 visible, fixed obstacle blueprints. Separate cases exercised a held key, repeated taps, invisible and unexplored targets, metadata, a creature and a lock. Real keyboard play used two taps. The fallback is for the approached square. There is no claim for obstructions elsewhere in a large actor's footprint.
* A separate copy of the production traveler kept tick 24337, position, 11/43 HP, 705 drams, 32 inventory entries and three tracked effects through Continue and saving. All four original file hashes matched.
* Apple silicon, Unity 6000.3.4f1, private Mac GameBootstrap. The private build reported 18.1 seconds, zero errors and four warnings. No controller hardware, full regression or public app refresh. Only the rim received a fresh Continue replay after the blocked step.
* Independent design, source and recorded gameplay reviews. Local receipts in `~/coo-verification/runs/RimStep20261215` include `prior.log`, `red.xml`, `final.xml`, `play.log` and `rim-save-compatibility.json`.

When checking a readable obstacle, try the ordinary movement input too. The view and the attempted step answer different questions.
