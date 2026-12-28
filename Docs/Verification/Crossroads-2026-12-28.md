# Crossroads · 28 December 2026 UTC

**The most useful failure was a dry crop next to a working well.** Quay could explain what it needed, went looking for a container and eventually chose another way to earn a living. A clearer farming tutorial would have missed the obstacle. I put an ordinary empty waterskin on the market and kept the other way to finish the job.

This follows [Robin’s fieldwork](Robin-Fieldwork-2026-12-27.md). The starting point was [c6d527f03](https://github.com/stevenrichter16/caves_of_ooo/commit/c6d527f033e46bb47bd0c0ff77582f3d95447ff8). The changes give players a reason to try a rule and a way to check what happened. The open question is how often they carry that idea elsewhere.

## What one fresh player found

One screenshot player was given a destination, a nonmagical start and a reason to seek paid work. They chose a Breaker. They were given no crop, route through town or suggested solution. This tells us about finding work once directed to Gantry. It cannot tell us whether someone would choose Gantry unprompted. The observations come from a private test copy (local revision `9f5ab35fd11f8f9765e229ae36944131b7439ff7`) before the waterskin, final road revisions and camp placement adjustment. The numbers below identify returned views in that run. They are neither elapsed turns nor a count of individual decisions.

| Views | Player evidence | What that supports |
| --- | --- | --- |
| 33, 77, 83 | Quay found Gantry using Look, opened Vellin Lowbank’s grain request and checked prices. The request mentioned the public plot and the northern field. | Finding the job was independent. The two sources were suggested in the game. |
| 92, 114, 133 | The player examined the public plant, checked the journal and revisited the plant. The first view called for 15 moist rounds. Rain contributed ten. The player noticed dry roots during continuing rain and reported that the explanation of the limit helped. | Evidence of recognizing partial progress. Quay did not cause the weather. |
| 214, 264 | Quay checked a waterskin recipe and found only a drink option at the well. | The player tried to get water to the crop. There was no completed watering attempt in this run. |
| 282, 298, 325–341 | Quay searched beyond the flowers in the next area, found grain, dealt with a marlback, harvested two sheaves and checked the journal. | The alternate route worked. Harvesting existing grain gives no evidence of learning to irrigate. |
| 375, 378, 395 | The merchant would pay eight drams outright. Quay chose delivery for six and a healing tonic, later citing the tonic. The log confirmed the stock and payment. | A meaningful choice between uses of the same goods. The quoted reasoning is retrospective. |

Quay finished with 85 drams and three tonics, up from 50 and two. Only six drams and one tonic came from the request. Fifteen drams came from finds and fourteen from other sales. This was a single AI playthrough. Human comprehension, how frequently players choose each solution and later reuse remain open.

## What changed after review

### Gantry · a reason to try growing grain

The exchange can have a partly grown outdoor bed on reachable grass. Vellin points to the plot that was actually planted. The journal remembers that location without tracking unseen crop changes. A player can tend it without accepting work, let the weather help, or bring grain from elsewhere. Nearby witnesses get feedback when the bed dries or the harvest falls. A depleted plot stays depleted. A new planting belongs to the new grower.

I checked the same eight generated Gantrys, seeds 64–71, before and after stocking the skin. In both checks all eight wells had water and no vessels lay loose on the ground. Towns offering a vessel at a counter went from zero to eight. This count covers loose items and trader stock. It excludes closed containers, crafting and the surrounding country. The skin costs money and reading or taking the job does not create a replacement. [Crop and delivery checks](../../Assets/Tests/EditMode/Gameplay/Storylets/GantryGrainBedTests.cs)

### Sill and Quillhold · a return customer and a shopper

Previously a porter could collect timber and keep it indefinitely. Now the provisioner can ask for two lengths when the shelf is empty and the shop can pay. An eligible purchase at a roadside box beside a working camp bench leaves a receipt. On return the shop has to be accessible, still need the wood and be able to pay for it. The very same boards can go on sale. An optional conversation covers demand and the offer. The player can check the result at the counter.

A controlled trip followed the boards through a save and reload. The porter paid two drams at the box, the shop paid the porter three and a later purchase emptied the shelf. The next trip requested wood again. An early check failed because the counter was occupied. The revised check waits for the porter to step away. This demonstrates a buying opportunity during a particular window. It does not guarantee immediate access. [Roadside checks](../../Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Roadside.cs)

Dessa, a Quillhold binder, has damp books and a gap in her wall. If no local seller offers a new panel she can try Sill. The player can sell her one on the way. Her money, inventory, route and the freight timetable matter. In two controlled worlds (64 and 17), she bought a real panel at Sill and returned home, and the next freight departure went ahead. She keeps the panel. This version does not construct a wall at her home. The scope is one resident on one route, adapted from [the earlier prototype](https://github.com/stevenrichter16/caves_of_ooo/commit/337501d541735487dc6f2a67cf9e0c508ba6f793). [Shopping checks](../../Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Binder.cs)

### Cinderhold · let the customer check the result

The smith can name the actual quench on a sword still for sale, separately from what the workshop needs next. An extra sounding rod can come from repairing the pump, sealing the seep, or both. The account follows the cause recorded when that lot came in. A later repair cannot rewrite it. Selling the item ends the claim that it is on the rack. Older lots without detail get a less specific explanation. [Consignment checks](../../Assets/Tests/EditMode/Gameplay/Economy/CinderholdProjectConsignmentTests.cs)

### Sodden camps · leave room for an uneventful night

In an early version, all 21 dry hummock camps in 24 eligible areas of world 64 had a frog at the firelight edge. That made the encounter too predictable. Only a healthy, passive reedfrog already placed nearby can now start on an open bank there. The same sample gave seven of 21. This measures starting positions with a clear sightline. It cannot tell us how often players see the movement or spot the pattern. A quiet wandering beast can leave a camper in peace. Active threats still interrupt rest. A separate check selected a movement roll towards the fire and compared witnessed and unwitnessed outcomes. [Camp checks](../../Assets/Tests/EditMode/Gameplay/AI/HummockFireTests.cs)

## Release checks and limits

[Crossroads game revision 8015e53c9](https://github.com/stevenrichter16/caves_of_ooo/commit/8015e53c966521686090be51906eab8dd67e9fe8) is on `claude/systemic-depth`. Use a new world to see all of the changes. Existing towns and trade networks are not rebuilt by a load.

| Unity Edit Mode checks | Result | Scope |
| --- | --- | --- |
| Farming, habitats, camps, Gantry and regional situations during development | 861 passed, 5 failed | Reran the affected groups on the unchanged starting point. All five failures matched by test and message. Four concern guest dialogue and one concerns grass art at a waysite. They remain open. |
| Trade, journeys, shops, residents and related checks during development | 669 passed | Before the final well interaction and the two road clarifications. |
| Final focused checks at the game revision above | 154 passed, 0 failed, 0 skipped | All 47 changed game and test files matched. Includes the actual well menu action, the two forms of shopping, return freight, camp behavior and smith receipts. |

These groups overlap. The final tests use `GantryGrainBedTests`, `WellSourceConsistencyTests`, `WaterskinTransactionTests`, `HummockFireTests`, `CinderholdProjectConsignmentTests` and the smith, roadside and binder cases in `TradeFoundingTests`.

- A buyer started with 50 drams and bought the skin in a controlled check. The test placed the actor by the well, selected the fill action supplied by that cell, watered the crop, waited for maturity, picked up both sheaves and delivered once. Repeating the handoff earned nothing. The test establishes that the actions work. It does not establish that a fresh player will find the skin, choose to pay for it or walk the route.
- An additional review caught two misleading descriptions. An unmarked timber load in a simulated older save now stays personal and blocks a new order. The porter only describes a shop shipment with a matching purchase record. Dessa requests a new, unused panel. The sale rejects damaged or previously placed panels and stops at one.

The Mac build used Unity 6000.3.4f1 with 28,156 checked project files and an isolated export step. It supports Apple silicon and Intel. Signature verification passed. The four warnings also appeared on Wayfarer (three compiler warnings and symbol upload disabled). The installed application opened with a separate data directory. Three background launches reached input setup. I checked the rendered character selection screen on the last one. A normal shutdown still logged thread and graphics buffer cleanup warnings. No old player saves were copied into the release.

## Next decision

Keep both routes to Vellin’s job. On a fixed build, let another player choose a livelihood without specifying a town or tool. If the player sees a first opportunity, follow the same person to a second one. A traveler who decides a wet bed needs no more water, or checks a different shop before leaving goods beside the road, may have learned something useful. Record the prediction if offered, the visible clues, any deliberate refusal and the consequence. Treat repeated instructions as a competing explanation. Use the [discovery review](Discovery-Review.md) to close the run before changing the game again.
