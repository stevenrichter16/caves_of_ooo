# What stopped the bleeding?

At Morrowfast a traveler can read that a healing tonic restores HP and leaves bleeding alone, drink it, then immediately see “You stop bleeding.” Would that make the next bottle look like a cure?

A new warning before the drink would repeat the preview. A second log line could force a more useful hit or damage figure out of view. Instead, name natural recovery in the existing line when a successful roll actually ends the effect. The same cause already distinguishes shaking off a stun from its timer running out. Leave explicit cures, expiry and other removals alone. A traveler choosing between HP and a remedy should be able to repeat that decision without learning a false rule. A cure labelled natural, a clipped explanation or extra lines crowding out the next hit would be a reason to change this.

## Two ordinary drinks

Two private GameBootstrap runs began with copies of the same earned save at (59,9), tick 3610. The traveler had 18/44 HP, bleeding, two healing tonics and two adjacent sari-snakes. Open the pack with the keyboard, select the tonic, drink once, then close the pack and read the log. Each run returned to inventory at tick 3620 with one tonic left and one empty tonic flask. The encounter and rolls ran normally.

| Run | What the traveler saw | Fresh Continue |
| --- | --- | --- |
| Bleeding stopped | “You heal 23 HP.” The flask came back. “You stop bleeding naturally.” A hit for 6 left 35/44. | 35/44, no bleeding, same turn and stock. |
| Still bleeding | A hit left 29/44. Bleeding dealt 1 and remained visible in Focus. | 28/44, bleeding, same turn and stock. |

Other combat rolls varied too. The HP difference does not measure how much natural recovery is worth. The useful comparison is whether the game credits the tonic with curing bleeding.

![A healing tonic restores 23 HP, then bleeding stops naturally before the next hit.](1-recovery.png)
![The same action from the same start leaves bleeding active at 28/44 HP.](2-recovery.png)
![Fresh Continue still shows bleeding and the one point of bleeding damage.](3-continued.png)

## Scope

Four new player and other-actor recovery cases failed against the old wording, with 18 passing controls. All 289 focused EditMode tests passed after the change. They include explicit removal, ordinary stun expiry, dodge restoration, effects, messages and healing checks. The existing cause on removal drives the wording. No roll, turn, duration, item or save format changed. Stun and other-actor wording were checked in native tests only.

The private Mac build succeeded with four warnings. An isolated copy of the traveler’s personal save retained tick 24337, 11/43 HP, 705 drams, 32 pack entries and the checked equipment effects through Continue and resave. All four protected file hashes matched. The normal slot was never played. No public package, full regression, performance comparison or hardware controller pass here.

Independent design and source review checked the distinction between recovery and expiry. Recorded gameplay review checked the visible wording and outcome. The next check moves to bystanders and cover. When two events happen in the same turn, show which event caused the change.
