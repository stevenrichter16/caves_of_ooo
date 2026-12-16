# A fight seen from the dispatch yard

When the traveler sees a scrabbler attack an unseen creature, the blow can be a reason to investigate. The old combat log gave the answer away. A miss named Copperstripe, and a hit even gave the hidden target’s anatomy and health.

The new report uses the traveler’s view when contact begins. An attack by a visible creature remains worth reporting even when the outcome is hidden. Participants keep their own feedback. A fight without a player present retains the existing simulation reports. Visibility includes a known edge of a larger body. Damage, reactions, equipment drops and the game clock run independently of these messages.

## Four matched views

A private Mac player continued the saved Gleaners’ yard encounter at tick 507. The traveler at (62,16) waited once. The scrabbler at (64,16) had 9 HP. Copperstripe moved from (65,16) to (64,17). At tick 517 the scrabbler still had 9 HP and Copperstripe had gone from 12 to 7 in all four runs.

| Who was visible | What the new contact line disclosed |
| --- | --- |
| Scrabbler alone | The scrabbler attacked something. |
| Both | The scrabbler hit Copperstripe for 5. The line included the location of the hit and 7 HP remaining. |
| Copperstripe alone | Something hit Copperstripe. The attacker’s name and equipment stayed private. |
| Neither | No new contact line. |

The shots show retained history. Compare the newest line. The old miss is a separate reproduction. The four updated runs use the same AI random seed, 23, for both creatures to hold the chosen action steady. These were controlled visibility changes to the existing named yard fixtures. No hit, damage, death or healing result was injected. The original hidden hit is recorded in `CombatPursuit20261216/fixed-regain-hidden-again/further.txt` under the local verification runs.

Each branch went through fresh Continue, comparing positions, HP, pursuit state, the action log, the traveler’s inventory and equipment. Independent gameplay review confirmed that no hit repeated. Earlier messages stayed in history. A separate copy of the normal save retained tick 24337, 11/43 HP, currency, position, 32 inventory entries and the three effects on item 2075. All four original file hashes matched again.

## Boundaries and review

The first focused group caught 21 failures, including the forced equipment drop and an unseen thrower. Independent review found another disclosure on a surviving body. A new test reproduced the severing and loss-of-use notices. The same check now applies to regrowth and recovery. The visibility fixtures explicitly set both the visible and explored flags for named contacts. The defense grammar test now puts the expected speakers in view.

The final focused run passed 1,026 tests. It covers misses, blocked and zero-damage contacts, ordinary, critical and lethal results, a visible footprint edge, late player tagging, no traveler in the zone, defenses, physical throws, hidden drops and body changes. The yard exercise used ordinary waiting and direct NPC attacks. The other variants have native test coverage. This result does not cover every bespoke skill, status message, sound or animation, a full suite, or a new public build.

Local evidence is in `~/coo-verification/runs/CombatWitness20261216`, including `red.xml`, `follow.xml`, `full.xml`, `fixed-*-verified.json`, `live-*.log` and `direction-save-compatibility.json`.

![Before the fix, even the scrabbler’s miss named an invisible creature.](1-impact.png)
![The visible scrabbler attacks something. The target’s name and health stay private.](2-impact.png)
![With both actors in view the same hit names Copperstripe, with five damage and seven HP left.](3-impact.png)
![With the attacker hidden the defender remains visible. Only the new bottom message describes this contact.](4-impact.png)
![When neither creature is visible no new hit appears. The previous history stays intact.](5-impact.png)
