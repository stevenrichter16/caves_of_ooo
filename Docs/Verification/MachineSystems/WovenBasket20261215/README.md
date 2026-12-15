# Carry the basket or take just the goods

A gatherer has two mendleaf sprigs. The light basket by the bedroll says it is for carrying things. You could open it, put your sprigs in beside the honeycomb and leave them there. You could not take the basket with you. The same thing happened at a second loose basket.

**C** now offers **Open** and **Take basket**, with the combined weight. Open still lets you leave things behind. **G** picks up a basket underfoot. A basket weighs 1 lb empty and holds six entries. Its contents count toward the same carry limit as loose items. No packing skill, recipe or new storage currency is needed.

## What changed in play

The private Mac player used existing saves and ordinary inputs. These were separate visits to the same starting points. The Grovelands character had a previously supplied hatchet. The sprigs came from the west plant in the [compost row walk](../CompostRow20261215/README.md). The second region used an earlier controlled marsh save. No basket, contents or currency was injected for these checks.

| Choice | Observed result |
| --- | --- |
| At (42,19) in Overworld.2.6.0, inspect the basket southeast and back out | At 3930 the basket still held honeycomb 7134 and both sprigs in stack 15344. Nothing moved and the purse stayed at 104. |
| Take the 4 lb basket, step west and save | Basket 7132 entered the pack at 3940. At 3950 the traveler was at (41,19). Continue retained the exact basket and both entries. Drop left it underfoot at 3950. G recovered it with all three goods at 3960. |
| Open from the original position instead | Taking only the honeycomb cost the same one action. At 3940 both sprigs and the basket remained at (43,20). |
| Walk onto a different basket and press G | The first build blocked the step. Wicker's material had marked the tile solid despite the basket's nonblocking physics. On the final build, the same save at (1,21) advanced from 3900 to 3910 at (1,22). G took basket 7178 at 3920. Continue retained glimmer brine 7179 and honeycomb 7180 inside it. |

## Why a coin stayed in the basket

A marsh basket can contain two gourds and coins. Picking up the whole basket keeps those coins physical. Taking coins out puts the money in the purse once, just like taking them from a ground container. **Collect 10 drams** states the result before spending the coins. Ordinary items still move intact.

From (12,17) in Overworld.19.7.0 the traveler walked 27 steps to (8,4). At 5560 basket 18084 was north with two separate frog oils, 18085 and 18086, and two coins in stack 18087. Both choices below began from that position.

- Open and take the coins. At 5570 the purse had risen from 17 to 27 drams. The basket and both oils stayed on the ground at (8,3).
- Take the 5 lb basket. At 5570 the purse still held 17 drams. Continue and cancel collection kept that amount and both coins. Confirming in the pack took no further time. The purse reached 27, the pack fell from 56 to 54 lb, and both oils remained in the 3 lb basket. Another Continue retained the money and both oils with no second payment.

[Take the load](01-weight.png) · [Open it instead](02-open.png) · [Collect the coins in the pack](03-collect.png) · [Keep both oils](04-remaining.png)

Opening first is valuable when short on capacity or leaving supplies for later. Taking everything saves individual transfers but charges for the shell too. A second payment, a free pickup, or the disappearance of the remaining goods would break the choice. Testing from the ground exposed a blocking tile that testing adjacent pickup alone had missed.

## Scope and evidence

- All ordinary basket loot tables, including referenced tables, are checked through physical pickup. Tests also cover the last pound of capacity, nested goods, locked and reserved storage, late changes to contents or ownership, a moved basket, and a full purse.
- Ordinary saved baskets keep their identity and contents. The migration clears the old wood collision signature on the two supported basket shapes. It preserves explicitly solid physics and other materials. No global collision or material rule changed.
- The Morrowfast supply basket stays a 35 lb hauling job with its original parcel. The freight test now uses that generated cache. Fixed chests, placed sacks and assigned deliveries keep their own rules. The four carried storage types tested for coin collection and movement are the field satchel, woven basket, camp box and base chest.
- The portable icon check uncovered a missing mapping for brush kindling. It now shares the existing wood icon. The deposit test checks the actual purse change and empty container after collecting coins.
- Initial native runs reproduced ten pickup and migration failures, seven interruptions or currency failures and three movement failures in separate batches. The first broader run passed 1453 of 1456. The focused movement rerun passed 146 of 146. The final broader selection passed all 1,470 with no skips. These are overlapping checks.
- On a separate copy of the normal traveler, Continue and quicksave matched turn 24337, Overworld.16.2.0 at (73,8), 11/43 HP, 705 drams, 32 carried identities and counts, and the existing temper and three effects. The four original save files matched their pretest hashes. This checks those fields on this save, with no claim about every possible saved world.
- Private Mac build only. Four warnings and no errors. No new public package, full regression or performance measurement. The screenshots capture the game menus against the private player's dark background. Independent review checked the design, final source and recorded play.

Local receipts are in `~/coo-verification/runs/WovenBasket20261215`. See `walkproof.log`, `final-haul.log`, `final-back.log`, `final-open.log`, `marsh2.log`, `wallet2.log`, `direct2.log`, `return2.log`, `walkfinal-save-compatibility.json` and the native XML results. The earlier failed step is in `wild-again.log`.
