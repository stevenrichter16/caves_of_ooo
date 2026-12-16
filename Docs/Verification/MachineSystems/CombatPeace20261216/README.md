# Can we get away together after Calm?

December 16, 2026 · Private Apple silicon Mac player · GameBootstrap

When Kesset Lowbank is already fighting a snake, will a successful Calm buy enough time to retreat? A new caster should be able to walk away. A traveler protecting a camp should be able to leave a recruit on Stay. Someone who deliberately resumes the fight should get assistance again.

Requiring Stay would leave the recruit behind. Making a calmed creature immune would stop an unrelated villager from fighting it. Instead a direct recruit who can see a calmed opponent holds back against that opponent. If a different opponent attacks, the recruit can answer. A miss, an old wound and fresh harm are three different events.

## Matched encounters

The starting saves come from [Kesset's earlier recruitment and orders](../CombatOrders20261216/README.md). We supplied Calm in slot 6, moved the same controlled snake into a clear northeast line and used normal hotbar, direction, wait, movement and Continue inputs. The checks used the same starting actors and orders. Damage rolls can differ between runs.

- **Stay.** Kesset was at (37,8) with 11/20 HP, bleeding, with a reply already pending against the snake at (38,8). Before the change, Kesset missed once after Calm, then another tick of bleeding prompted a second attempt. The hit dealt 2 damage and broke the peace. The snake bit back for 5. At 2320 Kesset had 2 HP. With the fix Kesset made neither attempt. Two bleed ticks still cost Kesset 2 HP, leaving 9. The snake had 14/14 HP and two of its turns had elapsed under Calm.
- **Follow.** A live bite had started a hunt. We moved the snake to (40,6). In the old player Kesset stepped northeast to (38,7) while the snake was already peaceful. From the saved chase in the new player Kesset stayed at (37,8) under Follow. Cancelling aim instead spent no time or cooldown and preserved the hunt. On our next westward step Kesset headed northeast after the snake.
- **Retreat.** For a longer comparison we removed only the bleeding before casting. Kesset kept 7/20 HP. After a fresh Continue we walked west five cells to (32,9). Kesset followed to (34,9). The smith Yevven Ternfold missed the snake and the peace held. On the next turn he hit for 3, breaking Calm at 11/14 HP. He was never recruited.
- **A second threat.** From the saved Stay outcome we introduced another sari-snake at (37,7). That snake (12620) bit Kesset. Kesset replied against 12620 and missed. It then killed Kesset. The original snake (12619) stayed peaceful with all 14 HP. The contact record distinguishes the two even though both names are the same. Calm did not treat Kesset's wounds or protect the scribe from a different enemy.
- **Resuming the fight.** From the long retreat's starting Continue, a controlled zero-damage event changed nothing. Arc Bolt then dealt 5 direct damage and Kesset resumed pursuit. The snake finished the turn at 7/14. The log did not account for those other two points. That discrepancy is the next check.

![Stay, with the original bite, the successful cast and both remaining bleed ticks.](1-stay.png)

![The traveler and Kesset move west while the smith stays with the snake.](2-follow.png)

![Yevven misses, then breaks Calm with a hit for three.](3-witness.png)

![Arc Bolt deals five and the snake is stunned.](4-bolt.png)

## Scope and verification

The rule uses the same saved fragile peace and current recruit relationship. It applies when a hunt resumes, help is requested, a reply is queued or spent, and a committed attack starts or comes due. A cancelled windup still costs recovery. The recruit must actually see the affected body. Hearing a noise behind a wall can still guide pursuit. Ordinary dialogue and work truces do not give their subjects protection. The player only receives named Calm messages for observable targets. No new saved fields or global faction changes.

The first run had 11 expected failures among 59 cases. Extended coverage exposed 15 failures in 134. The first broad run passed 1,015 of 1,016. The older recast fixture expected named feedback without making the target visible. It now puts that contact in view, paired with explicit unseen cases. Independent source review caught the hearing exception, reproduced in three failing cases among 78 before the correction. The active sense still controls ordinary tracking.

All 1,125 final focused EditMode cases passed, including 65 companion order cases. Independent design, source and recorded gameplay reviews checked the visibility boundary, pending attacks, the treatment control and the second snake’s identity.

Eight fresh process comparisons covered the saved Stay and Follow cases, with repeated loads of the common branch points. They compared the tick, positions, health, visible actors, party orders, current hunts, pending reply and Calm age, then checked carried and equipped items on re-save. The separate traveler-copy check preserved tick 24337, 11/43 HP, 32 carried entries, 705 drams and all three temper effects. The four original files matched their pre-run hashes.

Raw evidence is in `~/coo-verification/runs/CombatPeace20261216`. See `before-reply/wait1.txt`, `old-follow/cast.order`, `stay`, `hunt`, `cancel`, `long`, `follow`, `hit`, `rival/contacts.txt`, the individual Continue comparisons and the XML reports. A separate test using a still-electrified target was unsuitable as a peaceful baseline because ongoing injury broke Calm. A setup attack killed a second test target before casting and was excluded. Neither is counted as a successful comparison. The hearing, intercepted windup and hidden-message cases were native checks. No public build, full regression, hardware input or performance claim.
