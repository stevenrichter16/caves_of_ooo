# Who is safe under the cloth?

December 16, 2026 · Beating, south of the First Tent · Private Mac player

A sworn host crosses the southern edge of the First Tent. A wayfarer claims protection. Three pursuers and a sari-snake are close by. **People must spare the guest for three days. The promise gives the host no protection. Beasts can attack either traveler.** You can fight the snake without breaking your oath. Striking your own guest breaks it.

![The arrival notice explains who is protected](01-arrival.png)

## What changed

Look used to say “guest-right holds” with a timer. A new host could reasonably wait, believing both travelers were safe. Giving the host immunity would change the cost of taking someone in. Requiring another confirmation would slow down a claim that a sworn host already promised to accept. The arrival notice now explains the danger. Look and Examine distinguish the host’s guest, the player as a guest and a stranger’s protection. They keep the remaining time. At the boundary, the effect says it is ending until the guest’s next turn removes it. Visible expiry names the guest. Hidden changes no longer identify someone outside view.

![Look at the wayfarer shows the promise, risk, oathbreaking and remaining time](02-focus.png)

One more problem surfaced on crowded maps. With room only for a guest, the game could spend one of three claims and immediately pay the host. An arrival now needs a guest, a pursuing party and a working oath. Failed placement spends the map’s one roll and leaves the lifetime count unchanged. Older guests with missing pursuit records keep protection. They cannot pay an unearned gift. An expired oath, dead host or rejected payment cannot mark a rescue complete. A successful payment now names the amount. No save fields changed.

## What happened in play

The setup used the existing seed 65 checkpoint at the First Tent. Earlier setup supplied placement in the settlement, standing, swearing and the hotbar assignment. The salt-carrier from The Clan at the Poles is a separate person. Normal movement from the active job at tick 3820 crossed the southern edge at (18,0). The wayfarer at (16,2) had 20 HP, host 2699 and expiry 7580. The traveler had 29 HP and no money. Keyboard inputs went through GameBootstrap in a private player with a test driver.

| Attempt | Observed result |
| --- | --- |
| Inspect, leave north and return south | Look showed 3,590 ticks left at 3990. At 4010 the same guest had the same expiry and three pursuers. A fresh Continue kept the claim. |
| Wait, interpose, or walk east in the original incident | Waiting exposed the guest to a snake. A southwest step into the guest was blocked. A pursuer struck the host. In a separate run, four east steps and four waits left the traveler with 3 HP and the guest with 11. These outcomes can vary. |
| Give a pursuer an existing attack order one step west of the guest | At (15,2), the pursuer switched to the host instead of attacking the guest. A fresh Continue retained the protection. |
| Give the adjacent spot and order to a sari-snake | The snake attacked the guest. At 4020 the guest had 17 HP. The guest fought back. |
| Shorten only the remaining oath for the pursuit comparison | An expiry of 4002 was still attached at 4010. The next guest turn removed it. The wayfarer reengaged the pursuer. A reload at 4000 repeated the expiry. |
| Compare a missing roster with a resolved party | With no roster, one wait paid 40 drams before the fix. The same setup now kept 0 drams. With the three recorded actors removed and their IDs retained, a wait paid 40 once. Both balances and the original guest protection persisted through separate reloads. |

![An adjacent sari-snake can injure the guest despite the oath](03-snake.png)

![Expiry names the guest while the pursuer is attacking the host](04-expiry.png)

The comparisons repositioned the nearby attacker and removed other threats from isolated branches. The initial arrival, walk away and waits used the generated encounter. The unmodified encounter included a sky-sari that could kill the host while the guest fought the snake. This is why the host still needs to watch the sky.

## The last pursuer

For the final payment test, I left one live pursuer at its original health with a supplied pursuit order beside the guest and cleared the other threats. The traveler stepped west and fought using normal movement. After the pursuer died, the traveler had 17 of 43 HP, the wayfarer still had 20 of 20, and the purse rose from 0 to 40 drams at tick 4080. A fresh Continue and two waits brought the clock to 4100 with 40 drams and no second gift. The empty legacy record remained unpaid in the same build.

![The rescue notice states the actual amount](05-gift.png)

## Checks and limits

- The expanded baseline had 11 failing cases and 78 passing controls. Follow-up tests caught the full-purse case, the ending label, and the missing amount. The closing Unity EditMode run passed 688 cases, with the opt-in saved-part contract generator skipped. This included no room, one possible pursuer, a party still present, prior withdrawal, personal hostility, health thresholds, gifts, ledger limits, visibility and old records.
- The controlled map with no arrival space, a full purse, a dead host, and exact half health were native tests. The matched empty roster was also reproduced in the player. This does not establish how often a naturally generated map runs out of room.
- The traveler’s standing started at the 200 cap. The native tests established +5 below the cap. The game can still report a reputation increase at the cap. A separate issue surfaced when the salt-carrier died while the player was leaving the settlement. Payment and reading the first oath remain distinct job options. Recheck the job’s displayed directions after the death of a required person.
- The initial encounter and controlled comparisons used a private Mac player. The final text-only change to the gift was then checked in the one-pursuer fight. The independent reviewer checked the design, source and recorded outcomes. On Apple silicon, Unity 6000.3.4f1 reported four build warnings and no errors. No public package, full regression, controller session, Intel run or performance benchmark.
- An isolated copy of the existing traveler continued and saved again. The location, tick 24337, 11/43 HP, 32 inventory entries, equipped gear, money and three tempered effects matched. All four source save hashes matched. Evidence stays in `~/coo-verification/runs/CombatGuest20261216`.

The most useful comparison was an actual pursuer and a snake at the same reach. Quiet turns alone would have left the blocked pursuers unexplained. In the same encounter, the sky-sari’s shadow was easiest to see after stepping away. Check the marked tile while the player is still on it.
