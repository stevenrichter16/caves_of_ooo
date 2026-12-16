# Changing equipment beside a scrabbler

A marlback scrabbler had just missed the traveler in the yard south of Gleaners. Would changing one item let it attack again? Equipment and Pack gave no timing cue. The prepared outfit menu already showed a cost. A traveler could reasonably expect the two methods to take the same time.

Ordinary placement and removal now say **No turn**. Removing an item is offered only on an occupied slot. The existing outfit rules stay in place. This makes it possible to weigh the convenience of switching a whole set against the risk of letting a nearby creature act. Adding another prompt for every ordinary change would slow down the free action without improving that decision.

## What happened in the yard

World 64, (62,16), tick 497, traveler at 40/40 HP, scrabbler one step east at 9/15. The starting point was the earned haul branch of [the dispatch yard comparison](../CombatYard20261216/README.md). No injected gear or enemies. In the earlier control, waiting took the clock to 507 and the scrabbler missed. Cancelling or removing the held item by hand stayed at 497. A miss alone tells you little about time.

| Action from the same start | Equipment on return | Tick | HP |
| --- | --- | ---: | ---: |
| Let Equipment choose a free slot | Hatchet left, dagger right | 497 | 40 |
| Choose the occupied left hand | Dagger left, hatchet in pack | 497 | 40 |
| Click Replace from the slot picker | Dagger left, hatchet in pack | 497 | 40 |
| Open placement from Pack, back out and remove the worn item | Both in pack | 497 | 40 |
| Remove from the controller menu | Both in pack | 497 | 40 |
| Back out of the replacement | Hatchet left, dagger in pack | 497 | 40 |
| Save A, remove the hatchet, save B, use unchanged B, then use A | Hatchet left, dagger in pack | 507 | 34 |

Choosing unchanged B stayed in the menu at 497. Loading A gave the scrabbler time to hit for 6. The injury was one observed outcome, not a fixed cost. After a fresh Continue, A was free and B cost one turn. In all seven branches a new process loaded the expected hands, pack, health, position, clock and nearby actors. Resaving preserved the same two items, hatchet 2072 and dagger 2708, with the other carried stock intact.

![Replacing the left-hand item by hand costs no turn.](1-confirm.png)
![The controller menu names the occupied slot and the time cost.](2-commands.png)
![The pack shows the timing beside each placement choice.](3-item.png)
![The two prepared outfits show different costs.](4-cost.png)
![The scrabbler acted after the outfit change and the traveler has 34 HP.](5-changed.png)

## What the player agreed to replace

A slot, automatic or manual replacement could act on an occupant that arrived after the preview. The confirmation now checks the displayed slots and displaced items before committing and again when the item is ready. A change requiring a new swap shows **Equipment changed** and defaults to **Keep current**. A simple veto still permits retry. A later slot cannot acquire an unapproved replacement while an earlier one is being cleared. The native tests supplied these interruptions. The yard runs exercised ordinary replacement, refusal by the player and the different turn costs.

## Verification and limits

- On the original behavior, the expanded group had 10 failures in 40 checks. Final focused Unity EditMode run passed 1,511 of 1,511, including the 12 new gear cases. Checked both pack labels on 75 carryable equippable templates, two display sizes, changing occupants at three event points, stacked units, a legacy inventory and empty slots. Template checks cover the menu, with one-handed examples in play.
- The wider run initially failed three partial salt transfers. The same three failed in 40 checks on unchanged 9529497ff. The test lots had incompatible capacity limits. Both now use the same limit for successful partial transfers. A separate check keeps different limits and proves refusal preserves both carriers, quantities and movement penalties. Production merging rules are unchanged.
- GameBootstrap ran in a private Apple Silicon Mac player using scripted keyboard, mouse and controller input. Independent design, source and gameplay evidence reviews completed. Continue on a separate traveler copy retained tick 24,337, HP 11/43, 32 pack entries and the three existing effects on item 2075. Four original save hashes matched. No full regression, physical controller, Intel or Deck execution claim.
- The separate attack comparison used four of these yard saves. With both items packed, a hit identified the left fist. The other trials identified the actual hand and item, including a miss and a second hand. The phrase “in the handwear” appeared twice on the receiving side. That is the next question. No attack rules changed here.

Local evidence is in `~/coo-verification/runs/CombatGear20261216`, including `edge.xml`, `baseline.xml`, `accept.xml`, `reload.log`, `proof-*-verified.json`, `direction-save-compatibility.json` and `bump.log`. The original ordinary removal, cancellation and waiting comparison is in the adjacent CombatAid20261216 run.
