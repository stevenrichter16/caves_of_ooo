# Which bed will get the sumpsieve?

A traveler in the Sodden has one young plant to the east. There is an open bed to the south and another to the southeast. Can they choose the right bed, free the original plot and keep the plant growing?

## Choice

I continued the [garden walk](../GardenCamp20261215/README.md) in Overworld.15.7.0 at (34,12) on tick 7620. The original relocation menu referred to the southern plot as (34, 13). I used C and the hoe to till the southeast grass. With both beds available, the menu asked me to distinguish (34, 13) from (35, 13) without showing my own coordinates. Cancelling left everything at 7630.

A packet already offers a bed by direction. From the plant's perspective the second bed is due south, but from the traveler's position it is southeast. The menu now says “southeast of you.” A bed where the traveler stands says “underfoot.” There is no extra prompt. Highlighting the action explains what travels with the crop. The internal command still points to the exact bed and rechecks it when chosen.

## Trying both beds

From one save at tick 7630 I tried three choices with sumpsieve 23330. The still stayed on the grass west of me. Cancelling the menu left the full turn available.

| Choice | What I saw at 7640 | Water in flask 9873 |
| --- | --- | --- |
| Wait one turn | The original bed had already caught its share of this shower. The crop was dry with all 48 growing rounds left. | 1 |
| Move to the bed south of me | Rain reached the crop. It grew one round and had water for 9 of the remaining 47. | 1 |
| Water from the flask | The crop grew one round and had moisture for 39 more. | 0 |

**South and back.** A separate Continue at 7640 confirmed the wet crop on the southern plot. The original soil had already recorded rain window 12. The southern bed went from unused to window 12 and the plant recorded rain at tick 7630. In the original walk I stepped east onto the first bed and used C to move the plant underfoot. The first move, walk and return each cost 10 ticks. Remaining moisture went from 9 to 8 to 7. Neither flask lost liquid. The shower supplied the water. Moving a crop by itself gives no bonus.

**Southeast.** After watering, I chose southeast. On tick 7650 a new Continue showed the same plant on (35,13) with water for 38 of the remaining 46 growing rounds. The original eastern bed immediately offered two kinds of seed. Growth advanced normally during the two turns. Neither destination required a second picker.

![The crop is east of you. Choose the bed south or southeast of you.](1-two-beds.png)
![Standing on the old bed makes it the underfoot choice.](2-underfoot-option.png)
![After waiting, the original bed had no rain left to give this crop.](3-reading.png)
![On the southern bed the shower reached it. Nine moist rounds remain.](4-reading.png)

## Scope

* All 40 authored crop definitions were checked. Each of the 38 normally harvested at maturity offered the action in its first two stages and lost it when ripe. The two other definitions, CandyCarrotCrop and EmberwheatCrop, keep their existing rules. The decision is made by the live crop and its bed. A separate test used a cultivated crop with harvesting enabled.
* Before the change 98 controls passed and three new cases failed on coordinates. All 643 final focused Unity EditMode cases passed, including both beds, all eight directions, underfoot and the existing checks for covered beds, stale commands and rollback.
* A separate production traveler copy kept tick 24337, position, 11/43 HP, 705 drams, 32 inventory entries and three tracked effects through Continue and a fresh save. Four production hashes matched.
* Apple silicon, Unity 6000.3.4f1, private Mac GameBootstrap with keyboard input. The private build reported 18.4 seconds, zero errors and four warnings. The tall Examine view meets the upper edge at this resolution. The state, name and controls are readable. No controller hardware, eventual harvest, full regression or public app refresh.
* Independent design, source and recorded gameplay reviews. Local receipts in `~/coo-verification/runs/TransplantDirection20261215` include `prior.log`, `red.xml`, `final.xml`, `play.log`, `showers.log`, `water.log`, `rain.log` and `garden-move-save-compatibility.json`.

The useful comparison was picking a destination to the side of the plant. Standing directly on it would have concealed a direction measured from the wrong square.
