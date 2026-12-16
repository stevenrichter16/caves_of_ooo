# Fight in place when held

At Morrowfast the traveler was caught by a wine-leaf sundew with one sari-snake north and one northeast. Could the player tell which inputs would let the snakes act, and could they still defend themselves without a learned skill?

## The missing action

Starting from the earned healing branch, the traveler took seven steps southwest and south. Both snakes followed. Entering the sundew took the traveler from (55,16) at tick 3690 to (54,17) at 3700 with 16/44 HP, acid and three turns of restraint. No enemies, items or conditions were injected.

Before the change, open ground east, the wall south and both snake directions gave the same result. The player could never make an ordinary attack. A separately cancelled Flurry cost nothing, and choosing Flurry north worked. The first movement listener had already rejected walking by the time the game needed to decide if a stationary action was possible.

Changing the order of the movement listeners could unlock a door or spend a grip escape attempt. Making every failed step wait would expose a new player to a round of damage. Instead, check the actual contact before starting a walk when a restraint leaves the player able to act. Use the existing hostility, territorial defense, attack and turn rules. Never pick a nearby substitute. Someone with no ability or spare supplies gets the same basic action as someone who can use Flurry.

## Matched play

All three corrected branches began on fresh Continue from the same tick 3700 save. The north snake had 4/14 HP. The northeast snake had 8/14. Trying to retreat east, stepping toward the southern wall and cancelling Flurry preserved position, HP, effects, both snakes and time. Each paid action below ended at (54,17) at 3710 with two turns of restraint. All three had another free blocked step after a new Continue. The saved inventory identities, counts, liquid amounts and the remaining snakes matched each branch.

| Input | What happened |
| --- | --- |
| Keyboard north | The northern snake died. The northeastern snake missed. Four acid damage left 12/44 HP. |
| Simulated left stick northeast and right trigger | The northeastern snake died. The northern snake hit for six. Four acid damage left 6/44 HP. |
| Wait | Both snakes remained. One hit for two, the other missed and the traveler countered for six. Bleeding dealt three and acid dealt four, leaving 7/44 HP. |

The differing rolls do not establish which choice is safest. The useful result is that the chosen direction determines the contact and every paid choice costs one turn. Earlier messages in the save retain their original wording.

A separate earned Morrowfast loop caught its maker at 2110. Two blocked attempts left the clock alone, two waits reduced the hold from two to one to gone, and walking back west worked at 2140. The log now reads “You catch in the cord loop.” The same subject rule covers catching fire and breaking through.

## Verification limits

Fifteen expected failures before the change. The final focused suite passed 913 cases, followed by 149 overlapping footprint and targeting checks. Native coverage included all eight directions, both movement restraints, all five full-action blockers, real enforcement versus a warning, concealed and departed actors, obstructions, door handling and a multi-cell creature whose visible edge differed from its anchor. Live play used the sundew and cord. Grips, Frostbind and the larger body were tested natively. Independent design, source and recorded-play reviews found no blocker.

Unity 6000.3.4f1 on Apple M5, private Mac only. The controller was simulated. A separate copy of the traveler at tick 24337 retained location, 11/43 HP, drams, 32 pack entries and tracked equipment effects on Continue and save. All four original file hashes matched. No schema change, new public package, full regression, benchmark, Intel or Steam Deck run.

Follow-up from the same screenshots: the acid reader advertised five damage a turn, yet the next turn dealt four in each branch. Check the countdown and resistance rules before changing the reader.

![Before the change, pressing north toward the snake gave only the hold message.](1-try2.png)
![A failed retreat explains that the traveler can still act.](2-open.png)
![Keyboard north leaves only the northeastern snake alive.](3-face.png)
![Simulated controller northeast leaves the northern snake alive.](4-corner.png)
![Waiting permits both snakes to act and gives the traveler a chance to react.](5-wait.png)
