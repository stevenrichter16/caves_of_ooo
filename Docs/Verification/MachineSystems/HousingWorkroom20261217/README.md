# A workbench between two boxes

A camp bench already worked in the open. Why carry walls? A first visit might justify only a bench and one box. On return I want to keep working stock at the bench and put finished gear by an exit. I should be able to do that even when no more weight fits in my pack. No extra productivity for counting walls.

## Matched trials

Private GameBootstrap on Apple M5, Mac only, using keyboard, virtual pointer and virtual controller. The same controlled clearing in Overworld.12.9.0 started at tick 4390 with a supplied portable bench, 15 loose panels, one door, one loaded camp box, five timber and other gear. The 97 lb total was within the controlled 150 lb limit. Times below are what the traveler actually spent, including walking and setting down the parts. Each turn here advanced 10 ticks.

| Layout | Result |
| --- | --- |
| Yard | Put down bench and box. Made a steam condenser into the pack at 4420, three turns. |
| 4 by 4 | Eleven panels and a door. Substituted a bench for the awning. Made the same tool at 4620, 23 turns. Left and returned through Continue. Separately made another box with four timber. On the last interior square to the south, C offered a panel and no box. This tests one arrangement only. |
| 5 by 5 | Fifteen panels and a door. Bench south, supply box west, second box made with four timber just northeast of the worker. At 4750 there was a clear square between the working position and the north door. Earlier menus offered only Pack and Camp box. Now a condenser can go to the northeast box in one turn at 4760. |
| Yard with two boxes | Same bench and box directions. Built the second box and finished the job at 4440, five turns. The shed is optional. |

![Two boxes, the bench and the central aisle](room.png)

## What changed

Choose the job on the source box, or open a specific ingredient and use Craft with. Check the ingredient amounts and where the tool will go. Only a source can reclaim slots freed by that payment. The job rechecks the receiver, including ownership, location, name, visibility, reservation, access and space, and claims it for the transaction. A stale choice cannot redirect the tool. No new persisted job or save format.

A slow pointer crossing other actions on the way back from choosing the second box used to send the result to the pack. Pack weight went from 34 to 36 lb. Click the choice row first. The destination stays selected across those rows. Confirm or click the chosen row again. Ordinary actions still take one click.

![Confirming the chosen destination](choice.png)

Two separate mouse runs used both confirmation paths. The pack stayed at 34 lb. Supply box 17597 spent spike 17601 and clay 15341. The full water flask, two perch and clay 17602 stayed inside. Door box 17620 gained condenser 17621. A fresh Continue kept that exact tool. With pack room I took it, opened the door and walked out at 4810 carrying 36 lb. The controller branch picked the other clay through Craft with, spent 17602 and retained 15341. These are alternative runs from a common save.

For the tight comparison the private harness marked Workshop and Orders, raised each clay and spike stack to two, limited the supply box to its five occupied slots and allowed one slot in Orders. Hard limits were set to the carried totals of 34 lb indoors and 51 lb outdoors. Trying a full destination spent no time or supplies. Making the tool from the second clay stack inside left one spike, one clay in that stack and two in the other. The supplies still filled all five slots. The tool went straight to Orders and survived a fresh Continue. The same work outside used the first clay. The labels now identify the opened holder as well as the quoted destination.

![Craft with from a full supply box](recipe.png)

![The finished tool on return](return.png)

## Limits and next choice

The traveler walked out with the tool. No porter entered, no person received permission, and the two boxes have no automatic pickup or protection. The bench was supplied. CampBench is a chance entry in TinkerStock, and this Sill tinker did not offer one in the inspected shop snapshot. Test ordinary availability before printing a second plan.

A private survey with forced sight suggested possible natural backing in the Stump. Ordinary travel on seed 65 reached pink stone at 2.1.0. The first panel went down before a sky-sari hit for 22 HP. At 5.3.0 a sky-sari occupied the planned first panel. At 4.4.0 a masonry face and nearby enemies made a poor comparison. At 5.5.0 the traveler reached a ledge with a predator in sight. No enemy or terrain was removed to qualify a site. Natural backing remains unproven in play. Earlier five-panel savings used supplied walls. Keep a freestanding option.

## Validation

The initial 219-case run had 18 failing cases. The changed tools passed 219/219, including all eight eligible tool recipes with identical marks on different boxes. Pointer and capacity coverage then passed 221/221 and a wider run passed 1,621/1,621. The subsequent title pass had one failure in 1,761. The abbreviated test fixture still had Takeable enabled, so it followed the loose-item label path. The final implementation shares the name formatter, and tests both that state and the real non-takeable placement. The final affected selection passed 550/550 including the corrected case. Counts overlap. No full regression or performance benchmark.

The final mouse trip selected the full west box, attempted it, changed to the northeast box and used Confirm. The source stayed full after partial payment. The exact tool and both marks survived Continue, including the Store tab. Independent source and screen review checked the slow pointer trip and the shorter first-click cue. On a separate copy of the normal traveler, Continue and resave matched the location, tick 24337, HP 11/43, pack, equipment, cash and electrified, poison and wet sword temper. All four original save hashes matched. No public rebuild or Intel test. Private run HousingWorkroom20261217 retains the scripts, source comparisons, XML, logs, save branches and original captures.
