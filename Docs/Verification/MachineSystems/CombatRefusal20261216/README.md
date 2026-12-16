# When a skill cannot act

In Morrowfast a bleeding traveler facing two sari-snakes tried an empty square. Could they tell why nothing happened and whether it was safe to try again?

## Decision

A beginner needs an instruction when the hotbar is empty. Someone who already knows the command needs a short reason when the target is wrong. Someone down to one dose or a few points of ink needs to know whether another attempt is possible. A second confirmation on every action would slow all three down. Predicting every skill’s rules in the input handler would duplicate the rules that already know why the attempt failed.

Keep the skill’s message. A rejected command that wrote nothing gets the ability name and “No turn spent.” Check whether the log changed during dispatch so repeating the same reason works. Give the controls for assigning an empty slot without assigning it automatically. This would be a poor trade if the message hid the last useful reason or if following it used time. Test both in the encounter.

## What happened

These branches started from copies of the same earned save with ordinary keyboard inputs in a private Mac player. The traveler was bleeding at (59,9), 18/44 HP, with 104 drams and two nearby sari-snakes. No enemies or abilities were supplied for play.

| Attempt | Observed outcome |
| --- | --- |
| Pick Shank or Flurry, then Escape | “Cancelled.” Both remained available. |
| Pick each again and point north | Previously “You have nothing to shank.” or “You have nothing to flurry.” was followed by “The rite fails to resolve.” The specific reason now stays last. Same turn, HP, bleeding and position. |
| Press 3 with the slot empty | The log gave M, choose an ability, then press 3. The same hint named 4 when trying the next slot. |
| Follow the prompt, close Abilities and press 3 | Flurry asked for a direction. After cancelling, saving and starting a fresh process, 3 still opened Flurry. The clock remained at 3610. Nearby actors, wet status, pack identities, counts and volumes matched. |
| In a separate branch try north, then retry south | The southern snake took 4 damage and died. Bleeding stopped naturally and the remaining snake missed. Tick 3620, 18/44 HP, one wet snake, same pack. Trying again showed 34 turns of cooldown. A fresh Continue and another attempt showed the same cooldown, position, remaining snake, HP and tick. |

## Boundaries

Seven expected failures in 46 focused checks reproduced the outdated behavior. All 312 checks in the expanded final batch passed in Unity 6000.3.4f1 on Apple M5. Number keys 1 through 0, repeat refusals, a silent handler, mouse dispatch, ink wording, energy, cooldown, targeting and HUD cases were included. The silent and ink examples used test handlers. Controller instructions were checked against the binding code. There was no physical controller run for this change.

The shared fallback observes synchronous log revisions. It cannot classify unrelated messages during dispatch or undo a broken handler’s side effects. The existing handled flag still determines whether the action spends time. No save format or power values changed. A separate Continue and save on a copy of the traveler at tick 24337 matched position, HP (11/43), 32 inventory entries, drams and the tracked equipment effects. All four original file hashes matched afterward. Private verification only, with no new public build, full regression, performance benchmark or Intel run.

Independent source and recorded-play reviews found no blocker. The captures show the sidebar. Binding was checked by invoking the key again after Continue. We did not wait for all 34 turns of cooldown. The practical test for future hints is to follow them, then try the same action after reloading.

![Before the change, a generic rite failure followed every empty direction.](1-empty2.png)
![After the change, cancellation and empty ground have distinct messages.](2-empty2.png)
![The empty slot tells the player how to assign an ability to 3.](3-choose3.png)
![A valid retry spends a turn. The log shows the result and cooldown.](4-retry.png)
