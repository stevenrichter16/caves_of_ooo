# Why am I still losing HP on dry ground?

December 16, 2026 · Sodden · Private Mac GameBootstrap

A traveler at (16,12) can see a peat bog to the west and mire just northwest. The mire's examination already warns of 1 acid damage per turn while coated. Previously the log confirmed getting coated and then went quiet as HP kept falling. Stepping away was easy to mistake for a cure.

## The same walk before and after

We resumed the [earlier bank visit](../PeatWater20261215/README.md) after drinking a healing tonic. The ground, pack, 40 HP and clock at tick 3050 came from that save. Movement, waiting, opening the log, saving and Continue used ordinary controls. No setup commands changed the two original walks.

| Action | Mire | Fresh water |
| --- | --- | --- |
| Step into the pool | 39 HP | 40 HP |
| Wait once | 38 HP | 40 HP |
| Step back onto the bank | 37 HP | 40 HP |
| Wait again | 36 HP | 40 HP |

All eight results matched the earlier player. The difference was the explanation. Each point lost now gets a line naming the bog mire coating. Plain water still reports getting wet without an injury.

![Earlier log ends at the initial coating despite four missing HP.](1-before.png)

![The same walk shows the coating causing damage on four successive turns.](2-mire.png)

### Returning with the coating

At tick 3080, back on the bank, the remaining coating measured 16. A new process loaded that exact amount and 37 HP. Two waits reduced the amount to 9 and then 2 while HP fell to 36 and then 35. On the next turn the coating expired. One more wait left the traveler at 35. Neither turn charged an extra point. This is one coating drying down. Standing still did not apply a fresh pool dose.

![Continue preserved two more losses. The log then recorded the coating wearing off.](3-dry.png)

### What the traveler can do differently

On the third action we tried the water directly south of the mire instead of returning to the bank. Both branches began that step at 38 HP with 23 coating remaining. The water became the dominant liquid, with 3 remaining after drying. The traveler was drenched and still had 38 HP after another wait. Walking back onto dry ground and waiting left 36 HP instead.

The existing mixing rule still compares the incoming amount with what is already on the creature. This example does not make every splash a rinse. The report says the traveler is drenched and the mire losses stop, but it does not explicitly say the water displaced the mire. Check this transition in a later pass, including cases where the incoming liquid is too small to take over.

### What counts as recovery

In a separate private control we started with a one-point injury and changed only the western pool liquid to convalessence. The first step restored 39/40 to 40/40 and reported exactly 1 HP. The same injury and walk in unmodified water stayed at 39/40 over all four actions. No natural healing happened to land during that comparison. A separate control with 100 acid resistance followed the original mire walk. It kept the coating and all 40 HP, without an injury message.

![The controlled pool restores only the missing point.](4-recovery.png)

## Scope and verification

The damage report uses the same typed hit, owner lookup and actual HP loss as other periodic effects. A lethal coating can no longer name an unseen thrower merely because the underlying attack has an owner. Attribution still uses the actual owner. Recovery uses the change in displayed HP across the capped write. Later reactions or healing are separate. This change adds no new save fields, turns, damage or healing.

The initial native comparison had 10 failures and 17 passes. The final focused checks had 910 passes with one optional saved-contract generator skipped. They cover all 30 shipped liquid definitions. Acid, bog mire, lava, Choir wort, iron-gall ink and convalessence change HP directly each turn. The remaining 24 do not. Hidden creatures, a fatal dose, credit, full resistance, modifiers and full-health recovery have native cases. The observed walks used bog mire and water, plus the supplied recovery and resistance controls. No claim of a natural convalessence pool at this bank.

Four fresh launches checked Continue with active mire, after it dried, after the water walk and after recovery. Clock, location, HP, visible actors, coating data, wet duration, pack and equipment matched on re-save. A separate isolated copy of the existing traveler kept tick 24337, 11/43 HP, 705 drams, 32 pack entries, seven equipped items and the short sword's three effects. The four protected save files retained their original hashes.

Independent design and source review checked attribution, damage routing and capped recovery. A separate review of the play records confirmed the HP changes and flagged the missing explanation when water replaced mire. Private Apple silicon player, Unity 6000.3.4f1. No public app rebuild, Intel, Deck, timing benchmark or full regression. External evidence is under `~/coo-verification/runs/CombatCoating20261216`.
