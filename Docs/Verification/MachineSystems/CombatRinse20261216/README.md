# Did the water wash the mire off?

December 16, 2026 · Peat bank · Private Mac player

**The log tells you which liquid is still on you.** A larger contact replaces the old coating. A smaller one or a tie leaves the earlier liquid in charge. The two amounts still add. Soaked is a separate condition and can outlast the coating.

In the [original walk](../CombatCoating20261216/README.md), stepping into the water only said “You are drenched.” The new line explains why damage stopped. Starting with the same 38 HP and 23 mire at tick 3070, I tried two ways out.

![Return to dry ground. The mire remains and HP drops to 37](01-bank.png)

![Step south into water. The log says water replaced the mire, and HP stays at 38](02-water.png)

## What happens if there is more mire?

A controlled variation set the remaining mire to 38 immediately before the same step. The water was insufficient. The log said the mire remained and the next damage line named it. The player could keep moving or choose another response. The amount after one turn was 61 because the existing mixing rule adds both amounts before drying.

![With more mire on the traveler, the same step leaves 37 HP and a continuing coating](03-short.png)

| Starting point or supplied change | After one step at 3080 | After fresh Continue and a wait |
| --- | --- | --- |
| Return to bank | 37 HP, 16 mire | Earlier bank evidence |
| Step into water | 38 HP, 3 water | 38 HP, coating gone, still soaked |
| Increase remaining mire to 38 | 37 HP, 61 mire | 36 HP, 54 mire |
| Replace southern pool liquid with lantern-beetle ichor | 38 HP, 45 ichor | 38 HP, 37 ichor |
| Replace southern pool liquid with felling-counter resin | 38 HP, 45 resin | 38 HP, 37 resin, health snapshot 38 |

![Controlled resin contact leaves the traveler at 38 HP. The original water object retains its name in this test](04-resin.png)

## The other liquids

The old swap changed stat modifiers alone. Now the new liquid takes responsibility for its own light and health snapshot. Resin remembers the HP at the switch. A different light that replaces an ichor light survives the coating and Continue. New changes keep the saved ownership flag current. For a historical save that already has an incorrect ownership flag, an unrelated light identical in radius and color cannot be distinguished from the original. No save fields were added.

The swimmer already had a radius-five light. Both controlled directions between water or mire and ichor kept it. Creating a light on a dark subject, removing it and replacing it before or after saving were verified in native tests, including identical and different replacements. No claim of natural resin or ichor pools at this bank. Test setup altered the liquid ID only. Private ordinary movement used the existing reedbank-drank save, with no setup changes on the first two branches. The short supply and unusual liquid branches were controlled.

## Verification

The first native group had seven failures, and independent review identified two more reproducible save failures. A wider run caught an old assertion requiring a stale snapshot to survive. The revised test checks that a new switch clears it, then supplies the historical stale value and confirms it cannot undo an injury. Final focused result was 442 passes and one optional contract generator skipped. All 30 shipped definitions were checked by name with visible and hidden subjects. The comparison includes an equal contact, an insufficient contact, a replacement and same-liquid re-entry. No changes to quantities, payment, time, damage values or the spent rescue guard.

Apple M5, Unity 6000.3.4f1. Four new launches matched recorded positions, HP, time, liquid, amount, wet status, light and snapshot on Continue. The separate traveler copy resaved at tick 24337 with 11/43 HP, 32 inventory entries, equipment and temper effects preserved. Four original save hashes matched. Independent design, source and gameplay review. Private evidence under ~/coo-verification/runs/CombatRinse20261216. Full regression and public package remain separate.
