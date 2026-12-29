# Did one leaf cure me twice?

December 16, 2026 · North Works · Private Mac player · GameBootstrap

**One leaf, one recovery.** The old item and the condition both announced the same change. No extra leaf went missing. The more important question was whether a player could tell a second exposure from a repeated message.

## Spend a leaf or keep walking

![Before the change, the log announces recovery twice for one application.](01-before.png)

![The same step and one leaf now give one recovery and one use line.](02-one-leaf.png)

We reopened the same saved encounter from [the confusion check](../CombatConfusion20261216/README.md) on the previous and revised builds. The isolated copy had supplied vapor, a leaf and a bladder. Two existing snakes had been moved farther away. At 3830 the traveler had 29 HP, Agility 20, dodge 8 and four turns of confusion. One step west took the traveler to (38,12) with three turns remaining.

* **Apply.** At 3850 the traveler had Agility 22 and dodge 11. The pack stayed open. Both builds had spent exactly one leaf and left the same carried items. Backing out before confirming preserved the turn, leaf, position and remaining effect.
* **Walk.** Five westward steps from the original save put the traveler at (34,12). By 3880 the penalty had cleared naturally with one recovery line and the original leaf. That is a checkpoint, not a fixed time saving. Applying the leaf immediately on the starting square also worked in this run. A drifting cloud makes staying put an unreliable way to test repeated exposure.

![After Continue, a fresh burst catches the traveler. Dodge drops to 8 and Focus shows four turns.](03-new-cloud.png)

After recovery we reopened the game and threw the remaining bladder one square west. At 3860 the new vapor caught the traveler. The log showed the earlier recovery and the new onset in order. The traveler retained 29 HP. A further Continue preserved this fresh confusion and the spent item.

## What did the medicine actually remove?

![Panacea clears three ailments. Stoneskin remains and the empty flask is back in the pack.](04-panacea.png)

On separate copies we supplied ordinary poison, gas poisoning and Stoneskin. Antidote cleared both poisons. Panacea also cleared a supplied charred condition. Each drink spent one item and returned one empty flask. Taking Antidote without poison still spent the drink and returned its flask, with no claim of a cure. Stoneskin remained. We supplied the indefinite effect that exposed a negative timer. Ordinary sources use finite durations. Poison, electrification and Stoneskin now read correctly with one turn or no expiry.

In a separate comparison the traveler waited with two levels of thirst, then stepped west onto water. The water relieved both levels and the log said so once. A partial drink still has distinct feedback.

## Can the traveler see a hidden treatment?

![In sight, the patchbearer takes one damage, recovers and drinks its antidote.](05-in-sight.png)

![Behind sandstone, the same treatment leaves the traveler’s log alone.](06-behind-cover.png)

The first wounded patchbearer healed from 4 to 20 HP in the open. Behind a wall it had never seen the threat and kept both remedies. Silence alone could not prove a hidden drink.

We repeated the comparison on two isolated copies with a stock marlback patchbearer at (43,12), its usual supplies and the same observed location of a hostile traveler stored in its pursuit. We added a sandstone wall to one copy, checked sight, then applied poison. Two ordinary waits let the actor take its own turn. In both runs the patchbearer went from 20 to 19 HP, cleared poison, spent its antidote and kept its healing tonic and one empty flask. Only the visible actor appeared in the log. The traveler received nothing. The separate saves kept each pack’s exact items on Continue.

## Coverage and limits

* The first comparison had 17 expected failures and 24 passes. We tested knotflax bandage, claspbean pulp, margincress ribbon, antidote, sumpsieve pad, burn salve, sootroot pulp, absentmint leaf, brinebutton paste and Panacea. The visibility check also enumerates blueprints with the cure part. Tests cover repeated exposure during removal, boons, cooling, real inventory costs and partial relief.
* The item reports use and each original effect reports removal before another effect can take its place. Filtering repeated words would have hidden a real second exposure. Two older field medicine tests also failed on 17744e883. They now check the drinker’s empty flasks and use the normal content factory on reload. The separate burning intensity assertion from the previous report remains open.
* After the final wording changes, 344 focused cases passed. The wider run passed FINAL_COUNT with one opt-in save contract generator skipped. The runs overlap. This was a targeted regression check. Independent design, source and recorded gameplay reviews challenged the visibility, ownership and repeat exposure cases.
* Nine outcomes were saved, reopened in separate launches and saved again. We compared recorded encounter observations and exact carried identities, counts and liquid volumes. An isolated traveler copy kept time 24337, position, 11/43 HP, 705 drams, 32 pack entries, equipment and three recorded temper effects. Four original save file hashes matched.
* Unity 6000.3.4f1 on Apple M5. Private player with scripted keyboard input. Setups supplied conditions, supplies or opponents. We did not test natural acquisition, every control device, Intel, frame performance or the public package. The public Mac remains at fbe40f122. An early observation script assumed every actor had a status component. That diagnostic failure was corrected before the recorded comparisons.

The local run under ~/coo-verification/runs/CombatCure20261216 holds the design questions, baseline and final test reports, observations, verification.log, verify-pair.log and the traveler comparison. A quiet log only proves discretion when the actor demonstrably spent the item.
