# Choosing an adjacent enemy with the controller

At Morrowfast a bleeding traveler could finish a wounded snake or attack a soaked one. The stick moved the red box, yet LB always took the first eligible neighbor in the zone. A keyboard step already let the traveler choose. Requiring a movement command or a forced attack to express the same choice made the highlight misleading.

With a held direction LB uses the first contact on that tile. A solid obstacle prevents searching behind it. A visible creature that does not block movement can still be selected on clear ground. Only hostility or current territorial enforcement permits an ordinary attack. Centering the stick keeps the immediate shortcut. A spent swing, including a miss, still costs its turn.

## Same earned position, different commands

The starting turn was 3610. The traveler stood at (59,9) with 18/44 HP. The south snake had 4/14 HP and the soaked southeast snake had 14/14. A passive observer on the existing attack callback logged the first defender before damage and reactions. Inputs came through the private Mac player using a virtual controller and keyboard. Individual damage rolls varied.

| Input | First contact and result |
| --- | --- |
| Before, point southeast and press LB | The cue was (60,10). The swing killed the south snake at (59,10). |
| After, same input | The southeast snake took 6. Both survived. Return attacks and bleeding left the traveler at 4/44 on turn 3620. |
| Point south and press LB | The first swing missed the south snake. A later Rejoinder killed it. |
| Stick centered or returned to center before LB | Both chose the south snake. |
| Southeast with the keyboard or a controller step | Both chose the southeast snake. |
| Force, then choose southeast | The southeast snake was first. Cancelling the prompt with B instead stayed at 3610. |
| Point north at empty ground | No attack and no time spent despite the other two available enemies. |
| Point south at Kesset in Gleaners | No attack. Both the traveler and warden stayed at 40 HP on turn 70. |

A fresh Continue restored both snakes at 4 and 8, the southeast snake still wet, and the traveler still bleeding at 4. The screenshots show the cursor and the outcome. The first defender was verified separately because the visible attack messages use the same name for both snakes.

![The red box marks the soaked snake southeast before the first attack.](1-aim.png)
![The first hit takes six health and leaves the southeast snake with eight.](2-exchange.png)
![After Continue the traveler has four health and both snakes remain.](3-continued.png)
![Kesset stays safe when ordinary LB points at a friendly warden.](4-exchange.png)

## Scope

Before the fix, 23 of 111 checks failed. Afterward all 523 focused checks passed. The roster comparison used 135 living, visible non-player creature variants with a brain, physics and rendering, assigned personal hostility, and a veto at the attack event to isolate selection. Other cases cover eight directions, concealed and removed targets, blocked cells, a visible footprint with its anchor hidden, deliberate force, current enforcement, repeated input and turn cost.

Independent source and recorded-play reviews found no blocker. The private build had zero errors and four warnings. An isolated copy of the traveler’s own save loaded and resaved at turn 24337 with 11/43 HP, the same location, 705 drams, 32 inventory entries and three quench effects. Four original file hashes matched. No public package, physical controller run or full regression here. The sidebar still shows the traveler while pointing. Check that separately before extending the cue.
